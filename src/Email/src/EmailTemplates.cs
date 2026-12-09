// Copyright (c) Fusonic GmbH. All rights reserved.
// Licensed under the MIT License. See LICENSE file in the project root for license information.

namespace Fusonic.Extensions.Email;

/// <summary> Template types whose rendering services get registered. Each type requires its own framework services, see the package documentation. </summary>
[Flags]
public enum EmailTemplates
{
    /// <summary> Razor views (<c>.cshtml</c>) with <see cref="EmailViewAttribute"/>, rendered by <see cref="RazorEmailRenderingService"/>. Requires MVC with view localization. </summary>
    RazorViews = 1,

    /// <summary> Razor components (<c>.razor</c>) with <c>IComponentModel</c>, rendered by <see cref="BlazorEmailRenderingService"/>. Requires an <c>HtmlRenderer</c>. </summary>
    RazorComponents = 2,

    All = RazorViews | RazorComponents
}

internal static class EmailTemplatesValidation
{
    public static void Validate(EmailTemplates templates)
    {
        if (templates == 0 || (templates & ~EmailTemplates.All) != 0)
            throw new ArgumentOutOfRangeException(nameof(templates), templates, $"Select at least one of the defined {nameof(EmailTemplates)} and no other values.");
    }
}
