using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace SLPerformance.Collections;

/// <summary>
/// Reference-identity equality comparer for UnityEngine.Object keys in HashSet/Dictionary.
/// Prevents calling overloaded Unity/custom Equals() or GetHashCode() on destroyed objects
/// (e.g. StatusEffectBase.Equals dereferencing destroyed.gameObject) and ensures Remove() works even after Destroy().
/// </summary>
public sealed class UnityObjectReferenceComparer<T> : IEqualityComparer<T>
    where T : class
{
    public static readonly UnityObjectReferenceComparer<T> Instance = new UnityObjectReferenceComparer<T>();

    private UnityObjectReferenceComparer()
    {
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool Equals(T x, T y) => ReferenceEquals(x, y);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int GetHashCode(T obj) => RuntimeHelpers.GetHashCode(obj);
}

internal static class UnityObjectCollectionPruner
{
    /// <summary>
    /// Removes destroyed UnityEngine.Object references from a HashSet (must use UnityObjectReferenceComparer).
    /// Allocates nothing when all entries are alive.
    /// </summary>
    public static int PruneDead<T>(HashSet<T> set) where T : UnityEngine.Object
    {
        if (set == null || set.Count == 0)
        {
            return 0;
        }

        List<T> dead = null;
        foreach (T item in set)
        {
            if (item == null)
            {
                dead ??= new List<T>(16);
                dead.Add(item);
            }
        }

        if (dead == null)
        {
            return 0;
        }

        for (int i = 0; i < dead.Count; i++)
        {
            set.Remove(dead[i]);
        }

        return dead.Count;
    }

    /// <summary>
    /// Compacts a List by removing destroyed UnityEngine.Object references in O(N) without allocations.
    /// </summary>
    public static int PruneDead<T>(List<T> list) where T : UnityEngine.Object
    {
        if (list == null || list.Count == 0)
        {
            return 0;
        }

        int writeIdx = 0;
        int removed = 0;
        for (int i = 0; i < list.Count; i++)
        {
            T item = list[i];
            if (item != null)
            {
                if (writeIdx != i)
                {
                    list[writeIdx] = item;
                }

                writeIdx++;
            }
            else
            {
                removed++;
            }
        }

        if (removed > 0)
        {
            list.RemoveRange(writeIdx, list.Count - writeIdx);
        }

        return removed;
    }
}
