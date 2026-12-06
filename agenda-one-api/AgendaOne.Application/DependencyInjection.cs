using System.Reflection;
using AgendaOne.Application.Common.Behaviors;
using AgendaOne.Application.DTOs;
using AgendaOne.Application.Features.Agendas.Commands.CriarAgenda;
using AgendaOne.Application.Features.Usuarios.Commands.CriarUsuario;
using FluentValidation;
using MediatR;
using Microsoft.Extensions.DependencyInjection;

namespace AgendaOne.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        var assembly = Assembly.GetExecutingAssembly();

        services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(assembly));
        services.AddValidatorsFromAssembly(assembly);
        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));

        return services;
    }
}
