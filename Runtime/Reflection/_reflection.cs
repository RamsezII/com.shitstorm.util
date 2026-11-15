using System.Collections.Generic;
using System.Reflection;
using System;
using Unity.Scripting.LifecycleManagement;
using UnityEngine.Assemblies;
using UnityEngine;

partial class Util
{
    [NoAutoStaticsCleanup] static readonly HashSet<string> reportedTypeLoadFailures = new();

    public static IEnumerable<Type> EGetAllDerivedTypes<T>(bool include_abstracts = false) where T : class => EGetAllDerivedTypes(typeof(T), include_abstracts);

    public static IEnumerable<Type> EGetAllDerivedTypes(this Type type, bool include_abstracts = false)
    {
        var assemblies = CurrentAssemblies.GetLoadedAssemblies();
        for (int i = 0; i < assemblies.Count; i++)
        {
            Assembly assembly = assemblies[i];
            foreach (Type candidate in GetLoadableTypes(assembly))
                if (candidate != null && (include_abstracts || !candidate.IsAbstract))
                    if (type.IsAssignableFrom(candidate))
                        yield return candidate;
        }
    }

    public static IEnumerable<Type> EAllTypes(bool include_abstracts = false)
    {
        var assemblies = CurrentAssemblies.GetLoadedAssemblies();
        for (int i = 0; i < assemblies.Count; i++)
        {
            Assembly assembly = assemblies[i];
            foreach (Type candidate in GetLoadableTypes(assembly))
                if (candidate != null && (include_abstracts || !candidate.IsAbstract))
                    yield return candidate;
        }
    }

    static Type[] GetLoadableTypes(Assembly assembly)
    {
        try
        {
            return assembly.GetTypes();
        }
        catch (ReflectionTypeLoadException exception)
        {
            bool firstReport;
            lock (reportedTypeLoadFailures)
                firstReport = reportedTypeLoadFailures.Add(assembly.FullName);
            if (firstReport)
            {
                string reason = null;
                foreach (Exception loaderException in exception.LoaderExceptions)
                    if (loaderException != null)
                    {
                        reason = loaderException.Message;
                        break;
                    }
                Debug.LogWarning($"Some types in {assembly.FullName} could not be loaded: {reason}");
            }
            return exception.Types;
        }
    }

    public static Type CastType(this string typeName, in bool include_abstracts = false) => TryCastType(typeName, out Type type, include_abstracts) ? type : null;
    public static bool TryCastType(this string typeName, out Type type, in bool include_abstracts = false)
    {
        type = Type.GetType(typeName);
        if (type != null)
            if (include_abstracts || !type.IsAbstract)
                return true;

        foreach (Assembly assembly in CurrentAssemblies.GetLoadedAssemblies())
        {
            type = assembly.GetType(typeName);
            if (type != null)
                if (include_abstracts || !type.IsAbstract)
                    return true;
        }

        type = null;
        return false;
    }

    public static bool TryCastType_filtered(this string typeName, in Type filter, out Type result, in bool include_abstracts = false)
    {
        if (TryCastType(typeName, out result))
            if (include_abstracts || !result.IsAbstract)
                if (filter.IsAssignableFrom(result))
                    return true;

        result = null;
        return false;
    }

    public static bool TryGetType<T>(this string typeName, out Type type, in bool include_abstracts = false) where T : class
    {
        if (TryCastType(typeName, out type))
            if (include_abstracts || !type.IsAbstract)
                if (typeof(T).IsAssignableFrom(type))
                    return true;

        type = null;
        return false;
    }
}
