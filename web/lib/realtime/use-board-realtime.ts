"use client";

import { HubConnectionBuilder, LogLevel } from "@microsoft/signalr";
import { useEffect, useRef, useState } from "react";
import { setRealtimeConnectionId } from "../api";
import { currentToken } from "../session";
import type { Card, CardMovedEvent } from "../types";

const HUB_URL = process.env.NEXT_PUBLIC_HUB_URL ?? "http://localhost:8080/hubs/board";

export type RealtimeStatus = "connecting" | "connected" | "reconnecting" | "disconnected";

export interface BoardEventHandlers {
  onCardCreated: (card: Card) => void;
  onCardUpdated: (card: Card) => void;
  onCardMoved: (event: CardMovedEvent) => void;
  onCardDeleted: (cardId: string) => void;
  /** Called after a reconnection: events may have been missed, so reload the whole board (HU-14). */
  onResync: () => void;
}

/**
 * Connects straight to the API's SignalR hub (Vercel functions cannot hold WebSockets),
 * joins the board group and forwards its events. Reconnects automatically.
 */
export function useBoardRealtime(boardId: string, enabled: boolean, handlers: BoardEventHandlers): RealtimeStatus {
  const [status, setStatus] = useState<RealtimeStatus>("connecting");
  const handlersRef = useRef(handlers);

  useEffect(() => {
    handlersRef.current = handlers;
  });

  useEffect(() => {
    if (!enabled) return;

    const connection = new HubConnectionBuilder()
      .withUrl(HUB_URL, { accessTokenFactory: () => currentToken() ?? "" })
      .withAutomaticReconnect([0, 1000, 2000, 5000, 10000, 10000, 30000])
      .configureLogging(LogLevel.Warning)
      .build();

    let disposed = false;

    connection.on("CardCreated", (card: Card) => handlersRef.current.onCardCreated(card));
    connection.on("CardUpdated", (card: Card) => handlersRef.current.onCardUpdated(card));
    connection.on("CardMoved", (event: CardMovedEvent) => handlersRef.current.onCardMoved(event));
    connection.on("CardDeleted", (payload: { cardId: string }) => handlersRef.current.onCardDeleted(payload.cardId));

    connection.onreconnecting(() => {
      setRealtimeConnectionId(null);
      setStatus("reconnecting");
    });

    connection.onreconnected(async (connectionId) => {
      setRealtimeConnectionId(connectionId ?? null);
      try {
        await connection.invoke("JoinBoard", boardId);
        setStatus("connected");
        handlersRef.current.onResync();
      } catch {
        setStatus("disconnected");
      }
    });

    connection.onclose(() => {
      setRealtimeConnectionId(null);
      if (!disposed) setStatus("disconnected");
    });

    // Deferred one tick: React's dev-mode double mount cleans up before the timer fires,
    // so no connection is opened and then aborted mid-negotiation.
    const startTimer = window.setTimeout(() => {
      connection
        .start()
        .then(async () => {
          if (disposed) return;
          setRealtimeConnectionId(connection.connectionId);
          await connection.invoke("JoinBoard", boardId);
          setStatus("connected");
        })
        .catch(() => {
          if (!disposed) setStatus("disconnected");
        });
    }, 0);

    return () => {
      disposed = true;
      window.clearTimeout(startTimer);
      setRealtimeConnectionId(null);
      void connection.stop();
    };
  }, [boardId, enabled]);

  return status;
}
