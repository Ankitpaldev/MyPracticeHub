using Microsoft.AspNetCore.Mvc.Razor;

namespace MyPracticeHub.Helpers;

/// <summary>
/// Enables organizing module Razor views under /Views/Ecommerce/{Controller}/{Action}.cshtml
/// without changing MVC controller route conventions.
/// </summary>
public sealed class ModuleViewLocationExpander : IViewLocationExpander
{
    public void PopulateValues(ViewLocationExpanderContext context)
    {
    }

    public IEnumerable<string> ExpandViewLocations(
        ViewLocationExpanderContext context,
        IEnumerable<string> viewLocations)
    {
        if (string.IsNullOrEmpty(context.AreaName))
        {
            yield return "/Views/Ecommerce/{1}/{0}.cshtml";
        }

        foreach (var location in viewLocations)
        {
            yield return location;
        }
    }
}
