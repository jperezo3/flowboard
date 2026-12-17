import { Suspense } from "react";
import { BoardSkeleton } from "@/features/boards/board-column";
import { BoardView } from "@/features/boards/board-view";

/**
 * The board id is only known at request time, and BoardView reads it with useParams,
 * so it needs a Suspense boundary under Cache Components.
 */
export default function BoardPage() {
  return (
    <Suspense fallback={<BoardSkeleton />}>
      <BoardView />
    </Suspense>
  );
}
