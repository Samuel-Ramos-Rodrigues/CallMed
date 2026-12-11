using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Razor.TagHelpers;
using Microsoft.AspNetCore.WebUtilities;

namespace MKSANCrud.TagHelpers;

[HtmlTargetElement("a")]
public sealed class CurrentPageLinkTagHelper : TagHelper
{
    [ViewContext, HtmlAttributeNotBound]
    public ViewContext ViewContext { get; set; } = default!;
    public override int Order => int.MaxValue;

    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        var url = output.Attributes["href"]?.Value?.ToString()?.Trim();
        if (string.IsNullOrEmpty(url) || !url.StartsWith('/') || url.StartsWith("//") ||
            url.TrimEnd('#').Contains('#') || output.Attributes.ContainsName("download") ||
            output.Attributes.ContainsName("target")) return;
        var request = ViewContext.HttpContext.Request;
        var parts = url.TrimEnd('#').Split('?', 2);
        if (!string.Equals(Normalizar(parts[0]), Normalizar(request.PathBase + request.Path),
            StringComparison.OrdinalIgnoreCase)) return;
        var destino = QueryHelpers.ParseQuery(parts.Length == 2 ? parts[1] : "");
        if (destino.Count != request.Query.Count ||
            destino.Any(p => !request.Query.TryGetValue(p.Key, out var valor) || !valor.SequenceEqual(p.Value))) return;

        output.Attributes.RemoveAll("href");
        output.Attributes.SetAttribute("aria-current", "page");
    }

    private static string Normalizar(string caminho)
    {
        var rota = caminho.TrimEnd('/');
        if (rota.EndsWith("/Index", StringComparison.OrdinalIgnoreCase)) rota = rota[..^6];
        return rota.Equals("/Home", StringComparison.OrdinalIgnoreCase) ? "" : rota;
    }
}
