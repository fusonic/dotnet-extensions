// Copyright (c) Fusonic GmbH. All rights reserved.
// Licensed under the MIT License. See LICENSE file in the project root for license information.

using System.Reflection;
using Fusonic.Extensions.AspNetCore.Blazor;
using Fusonic.Extensions.AspNetCore.Razor;
using Fusonic.Extensions.Mediator;
using Microsoft.AspNetCore.Mvc.Localization;
using Microsoft.Extensions.Localization;
using SimpleInjector;

namespace Fusonic.Extensions.Email;

public static class ContainerExtensions
{
    /// <summary>
    /// Registers the components for sending emails with Razor views and Razor components.
    /// Requires the framework services of both template types, see <see cref="RegisterEmail(Container, Action{EmailOptions}, EmailTemplates)"/>.
    /// </summary>
    public static void RegisterEmail(this Container container, Action<EmailOptions> configure)
        => container.RegisterEmail(configure, EmailTemplates.All);

    /// <summary>
    /// Registers the components for sending emails with the given template types.
    /// Required framework services, cross-wired from the <c>IServiceCollection</c>:
    /// <list type="bullet">
    /// <item><see cref="EmailTemplates.RazorViews"/>: MVC with view localization, e.g. <c>services.AddRazorPages().AddViewLocalization()</c>.</item>
    /// <item><see cref="EmailTemplates.RazorComponents"/>: <c>services.AddScoped&lt;HtmlRenderer&gt;()</c>.</item>
    /// <item>Both: <c>services.AddLocalization()</c>.</item>
    /// </list>
    /// </summary>
    public static void RegisterEmail(this Container container, Action<EmailOptions> configure, EmailTemplates templates)
    {
        EmailTemplatesValidation.Validate(templates);

        var options = new EmailOptions();
        configure(options);
        options.Validate();

        container.RegisterInstance(options);

        container.RegisterInstance(new CssInliner(options));

        container.RegisterInstance(container.GetInstance<IStringLocalizerFactory>);

        if (templates.HasFlag(EmailTemplates.RazorViews))
        {
            container.RegisterInstance(container.GetInstance<IViewLocalizer>);
            container.Register<IRazorViewRenderingService, RazorViewRenderingService>();
            container.Collection.Append<IEmailRenderingService, RazorEmailRenderingService>();
        }

        if (templates.HasFlag(EmailTemplates.RazorComponents))
        {
            container.Register<IBlazorRenderingService, BlazorRenderingService>();
            container.Collection.Append<IEmailRenderingService, BlazorEmailRenderingService>();
        }

        container.Register<ISmtpClient, SmtpClient>();
        container.Collection.Append<IEmailAttachmentResolver, FileAttachmentResolver>(Lifestyle.Singleton);

        container.Register(typeof(IRequestHandler<,>), Assembly.GetExecutingAssembly());
    }
}