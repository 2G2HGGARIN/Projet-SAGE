using System;
using System.Globalization;
using System.Reflection;

namespace Sage100.Integration.ObjetsMetiers.Com;

/// <summary>
/// Accès tardif (late binding) aux objets COM/IDispatch des Objets Métiers par nom
/// de membre, sans assembly d'interop. Reproduit la liaison tardive de VB.Net
/// (<c>Option Strict Off</c>) côté C# via <see cref="Type.InvokeMember(string, BindingFlags, Binder, object, object[])"/>.
/// </summary>
public static class ComLateBinding
{
    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    /// <summary>Lit une propriété (ou un champ) par son nom.</summary>
    public static object? Get(object target, string member)
        => target.GetType().InvokeMember(member,
            BindingFlags.GetProperty | BindingFlags.Public | BindingFlags.Instance,
            binder: null, target, args: Array.Empty<object>(), Inv);

    /// <summary>Affecte une propriété par son nom.</summary>
    public static void Set(object target, string member, object? value)
        => target.GetType().InvokeMember(member,
            BindingFlags.SetProperty | BindingFlags.Public | BindingFlags.Instance,
            binder: null, target, args: new[] { value }, Inv);

    /// <summary>Invoque une méthode par son nom.</summary>
    public static object? Invoke(object target, string member, params object?[] args)
        => target.GetType().InvokeMember(member,
            BindingFlags.InvokeMethod | BindingFlags.Public | BindingFlags.Instance,
            binder: null, target, args, Inv);
}
