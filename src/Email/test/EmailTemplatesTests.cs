// Copyright (c) Fusonic GmbH. All rights reserved.
// Licensed under the MIT License. See LICENSE file in the project root for license information.

using System.Globalization;
using Fusonic.Extensions.Email.Tests.Models;
using Fusonic.Extensions.Mediator;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using MimeKit;
using NSubstitute;
using SimpleInjector;
using SimpleInjector.Lifestyles;

namespace Fusonic.Extensions.Email.Tests;

/// <summary> Registration of a subset of template types: only the framework services of the selected types are required. </summary>
public class EmailTemplatesTests
{
    private static readonly Action<EmailOptions> Configure = o =>
    {
        o.SenderAddress = "test@fusonic.net";
        o.SmtpServer = "localhost";
        o.CssPath = null;
    };

    [Fact]
    public async Task AddEmail_RazorComponents_SendsWithoutMvc()
    {
        // Arrange
        var smtpClient = Substitute.For<ISmtpClient>();
        var services = new ServiceCollection();
        AddRazorComponentServices(services);
        services.AddEmail(Configure, EmailTemplates.RazorComponents);
        services.AddSingleton(smtpClient);

        await using var provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });
        await using var scope = provider.CreateAsyncScope();

        // Act
        await scope.ServiceProvider.GetRequiredService<IRequestHandler<SendEmail, Unit>>().Handle(CreateSendEmail(), CancellationToken.None);

        // Assert
        scope.ServiceProvider.GetServices<IEmailRenderingService>().Should().ContainSingle().Which.Should().BeOfType<BlazorEmailRenderingService>();
        await smtpClient.Received(1).SendMailAsync(Arg.Is<MimeMessage>(m => m.HtmlBody!.Contains("Some field.")));
    }

    [Fact]
    public void AddEmail_RazorViews_DoesNotRegisterRazorComponentServices()
    {
        var services = new ServiceCollection();

        services.AddEmail(Configure, EmailTemplates.RazorViews);

        services.Where(d => d.ServiceType == typeof(IEmailRenderingService)).Should().ContainSingle()
                .Which.ImplementationType.Should().Be<RazorEmailRenderingService>();
        services.Should().NotContain(d => d.ServiceType == typeof(AspNetCore.Blazor.IBlazorRenderingService));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(4)]
    [InlineData(5)]
    public void AddEmail_InvalidTemplates_Throws(int templates)
        => FluentActions.Invoking(() => new ServiceCollection().AddEmail(Configure, (EmailTemplates)templates)).Should().Throw<ArgumentOutOfRangeException>();

    [Theory]
    [InlineData(0)]
    [InlineData(4)]
    [InlineData(5)]
    public void RegisterEmail_InvalidTemplates_Throws(int templates)
        => FluentActions.Invoking(() => new Container().RegisterEmail(Configure, (EmailTemplates)templates)).Should().Throw<ArgumentOutOfRangeException>();

    [Fact]
    public async Task RegisterEmail_RazorComponents_SendsWithoutMvc()
    {
        // Arrange
        var smtpClient = Substitute.For<ISmtpClient>();
        await using var container = new Container();
        container.Options.DefaultLifestyle = Lifestyle.Scoped;
        container.Options.DefaultScopedLifestyle = new AsyncScopedLifestyle();
        container.Options.AllowOverridingRegistrations = true;
        container.RegisterEmail(Configure, EmailTemplates.RazorComponents);
        container.RegisterInstance(smtpClient);

        var services = new ServiceCollection();
        AddRazorComponentServices(services);
        services.AddSimpleInjector(container, setup => setup.AutoCrossWireFrameworkComponents = true);
        await using var provider = services.BuildServiceProvider(validateScopes: true);
        provider.UseSimpleInjector(container);

        await using var scope = AsyncScopedLifestyle.BeginScope(container);

        // Act
        await container.GetInstance<IRequestHandler<SendEmail, Unit>>().Handle(CreateSendEmail(), CancellationToken.None);

        // Assert
        container.GetAllInstances<IEmailRenderingService>().Should().ContainSingle().Which.Should().BeOfType<BlazorEmailRenderingService>();
        await smtpClient.Received(1).SendMailAsync(Arg.Is<MimeMessage>(m => m.HtmlBody!.Contains("Some field.")));
    }

    private static void AddRazorComponentServices(IServiceCollection services)
    {
        services.AddLogging();
        services.AddLocalization(options => options.ResourcesPath = "Resources");
        services.AddScoped<HtmlRenderer>();
    }

    private static SendEmail CreateSendEmail()
        => new("recipient@fusonic.net", "The Recipient", new CultureInfo("de-AT"), new SendEmailTestEmailComponentModel { SomeField = "Some field." });
}
