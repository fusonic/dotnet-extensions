// Copyright (c) Fusonic GmbH. All rights reserved.
// Licensed under the MIT License. See LICENSE file in the project root for license information.

using Fusonic.Extensions.AspNetCore.Blazor;
using Fusonic.Extensions.AspNetCore.Razor;
using Fusonic.Extensions.Mediator;
using Microsoft.AspNetCore.Mvc.Localization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Fusonic.Extensions.Email;

public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Registers the components for sending emails with Razor views and Razor components using Microsoft.Extensions.DependencyInjection.
    /// Requires the framework services of both template types, see <see cref="AddEmail(IServiceCollection, Action{EmailOptions}, EmailTemplates)"/>.
    /// </summary>
    public static IServiceCollection AddEmail(this IServiceCollection services, Action<EmailOptions> configure)
        => services.AddEmail(configure, EmailTemplates.All);

    /// <summary>
    /// Registers the components for sending emails with the given template types using Microsoft.Extensions.DependencyInjection.
    /// Required framework services:
    /// <list type="bullet">
    /// <item><see cref="EmailTemplates.RazorViews"/>: MVC with view localization, e.g. <c>services.AddRazorPages().AddViewLocalization()</c>.</item>
    /// <item><see cref="EmailTemplates.RazorComponents"/>: <c>services.AddScoped&lt;HtmlRenderer&gt;()</c>.</item>
    /// <item>Both: <c>services.AddLocalization()</c>.</item>
    /// </list>
    /// </summary>
    public static IServiceCollection AddEmail(this IServiceCollection services, Action<EmailOptions> configure, EmailTemplates templates)
    {
        EmailTemplatesValidation.Validate(templates);

        var options = new EmailOptions();
        configure(options);
        options.Validate();

        services.AddSingleton(options);
        services.AddSingleton(new CssInliner(options));

        if (templates.HasFlag(EmailTemplates.RazorViews))
        {
            services.AddScoped<Func<IViewLocalizer>>(sp => sp.GetRequiredService<IViewLocalizer>);
            services.AddScoped<IRazorViewRenderingService>(sp => ActivatorUtilities.CreateInstance<RazorViewRenderingService>(sp, new CurrentServiceScope(sp)));
            services.TryAddEnumerable(ServiceDescriptor.Scoped<IEmailRenderingService, RazorEmailRenderingService>());
        }

        if (templates.HasFlag(EmailTemplates.RazorComponents))
        {
            services.AddScoped<IBlazorRenderingService, BlazorRenderingService>();
            services.TryAddEnumerable(ServiceDescriptor.Scoped<IEmailRenderingService, BlazorEmailRenderingService>());
        }

        services.AddScoped<ISmtpClient, SmtpClient>();
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IEmailAttachmentResolver, FileAttachmentResolver>());

        services.AddScoped<IRequestHandler<SendEmail, Unit>, SendEmail.Handler>();

        return services;
    }

    /// <summary> Provides the current scope to services depending on <see cref="IServiceScope"/>. The scope is owned by the caller and not disposed here. </summary>
    private sealed class CurrentServiceScope(IServiceProvider serviceProvider) : IServiceScope
    {
        public IServiceProvider ServiceProvider => serviceProvider;

        public void Dispose()
        { }
    }
}
