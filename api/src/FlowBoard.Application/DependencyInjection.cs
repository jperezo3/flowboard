using FlowBoard.Application.Auth;
using FlowBoard.Application.Boards;
using FlowBoard.Application.Cards;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace FlowBoard.Application;

public static class DependencyInjection
{
    /// <summary>One handler per use case, registered with the built-in container (no MediatR).</summary>
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddSingleton(TimeProvider.System);
        services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly, includeInternalTypes: true);

        services.AddScoped<RegisterHandler>();
        services.AddScoped<LoginHandler>();
        services.AddScoped<DemoLoginHandler>();

        services.AddScoped<CreateBoardHandler>();
        services.AddScoped<ListBoardsHandler>();
        services.AddScoped<GetBoardHandler>();
        services.AddScoped<InviteMemberHandler>();

        services.AddScoped<CreateCardHandler>();
        services.AddScoped<UpdateCardHandler>();
        services.AddScoped<MoveCardHandler>();
        services.AddScoped<DeleteCardHandler>();

        return services;
    }
}
