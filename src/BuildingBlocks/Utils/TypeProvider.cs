using System.Reflection;
using System.Runtime.CompilerServices;
using Microsoft.AspNetCore.Mvc.ApplicationParts;

namespace BuildingBlocks.Utils;

/// <summary>
/// Utility methods for discovering assemblies and types using reflection.
///
/// This class is mainly used to automatically locate
/// endpoint classes, handlers, and application modules.
/// </summary>
public static class TypeProvider
{
    /// <summary>
    /// Determines whether a type is a C# record.
    /// </summary>
    /// <param name="objectType">
    /// Type to inspect.
    /// </param>
    /// <returns>
    /// True if the type is a record.
    /// </returns>
    private static bool IsRecord(this Type objectType) =>
        objectType.GetMethod("<Clone>$") != null || ((TypeInfo)objectType)
        .DeclaredProperties.FirstOrDefault(x => x.Name == "EqualityContract")?
        .GetMethod?.GetCustomAttribute(typeof(CompilerGeneratedAttribute)) != null;

    /// <summary>
    /// Searches all referenced assemblies for a type.
    /// </summary>
    /// <param name="typeName">
    /// Full name or short type name.
    /// </param>
    /// <returns>
    /// Matching type if found; otherwise null.
    /// </returns>
    public static Type? GetTypeFromAnyReferencingAssembly(string typeName)
    {
        // Get all assemblies referenced by the entry assembly.
        IEnumerable<string>? referencedAssemblies = Assembly.GetEntryAssembly()?
            .GetReferencedAssemblies()
            .Select(a => a.FullName);

        if (referencedAssemblies == null)
            return null;

        // Search loaded assemblies.
        return AppDomain.CurrentDomain.GetAssemblies()
            .Where(a => referencedAssemblies.Contains(a.FullName))
            .SelectMany(a => a.GetTypes().Where(x => x.FullName == typeName || x.Name == typeName))
            .FirstOrDefault();
    }

    /// <summary>
    /// Searches every assembly loaded into the current AppDomain for a matching type.
    /// </summary>
    /// <param name="typeName">
    /// Full type name or simple name.
    /// </param>
    /// <returns>
    /// Matching type or null.
    /// </returns>
    public static Type? GetFirstMatchingTypeFromCurrentDomainAssembly(string typeName) =>
        AppDomain.CurrentDomain.GetAssemblies()
            .SelectMany(a => a.GetTypes().Where(x => x.FullName == typeName || x.Name == typeName))
            .FirstOrDefault();


    /// <summary>
    /// Recursively discovers every assembly referenced by the specified root assembly.
    /// </summary>
    /// <param name="rootAssembly">
    /// Root assembly.
    /// </param>
    /// <returns>
    /// Read-only collection of assemblies.
    /// </returns>
    public static IReadOnlyList<Assembly> GetReferencedAssemblies(Assembly? rootAssembly)
    {
        HashSet<string> visited = [];
        Queue<Assembly?> queue = new Queue<Assembly?>();
        List<Assembly> listResult = [];

        // Use entry assembly if none supplied.
        Assembly? root = rootAssembly ?? Assembly.GetEntryAssembly();
        queue.Enqueue(root);

        // Breadth-first traversal of referenced assemblies.
        do
        {
            Assembly? asm = queue.Dequeue();

            if (asm == null) break;

            listResult.Add(asm);

            foreach (AssemblyName reference in asm.GetReferencedAssemblies())
            {
                if (!visited.Contains(reference.FullName))
                {
                    // Load will add assembly into the application domain of the caller. loading assemblies explicitly to AppDomain, because assemblies are loaded lazily
                    // https://learn.microsoft.com/en-us/dotnet/api/system.reflection.assembly.load
                    queue.Enqueue(Assembly.Load(reference));
                    visited.Add(reference.FullName);
                }
            }
        } while (queue.Count > 0);

        return listResult.Distinct().ToList().AsReadOnly();
    }

    /// <summary>
    /// Gets MVC ApplicationPart assemblies.
    /// These are additional assemblies contributing controllers, endpoints, or Razor pages.
    /// </summary>
    /// <param name="rootAssembly">
    /// Root application assembly.
    /// </param>
    /// <returns>
    /// Read-only collection of application part assemblies.
    /// </returns>
    public static IReadOnlyList<Assembly> GetApplicationPartAssemblies(Assembly rootAssembly)
    {
        string rootNamespace = rootAssembly.GetName().Name!.Split('.').First();
        IEnumerable<Assembly> list = rootAssembly!.GetCustomAttributes<ApplicationPartAttribute>()
            .Where(x => x.AssemblyName.StartsWith(rootNamespace, StringComparison.InvariantCulture))
            .Select(name => Assembly.Load(name.AssemblyName))
            .Distinct();

        return list.ToList().AsReadOnly();
    }
}