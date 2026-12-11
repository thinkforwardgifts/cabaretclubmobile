using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CabaretClub.Core
{
    /// <summary>
    /// Zero-allocation scene service locator for Cabaret Club Mobile.
    /// Replaces runtime FindAnyObjectByType / FindObjectsByType scans across gameplay, floor, and UI.
    /// </summary>
    public static class ClubSceneServices
    {
        private static readonly Dictionary<Type, UnityEngine.Object> Singles = new Dictionary<Type, UnityEngine.Object>(32);
        private static readonly Dictionary<Type, List<UnityEngine.Object>> Lists = new Dictionary<Type, List<UnityEngine.Object>>(8);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Init()
        {
            Singles.Clear();
            Lists.Clear();
            SceneManager.sceneUnloaded -= OnSceneUnloaded;
            SceneManager.sceneUnloaded += OnSceneUnloaded;
        }

        private static void OnSceneUnloaded(Scene _)
        {
            Singles.Clear();
            Lists.Clear();
        }

        public static void Register<T>(T instance) where T : UnityEngine.Object
        {
            if (instance == null) return;
            Singles[typeof(T)] = instance;
        }

        public static void Unregister<T>(T instance) where T : UnityEngine.Object
        {
            if (Singles.TryGetValue(typeof(T), out var cur) && cur == instance)
                Singles.Remove(typeof(T));
        }

        public static void RegisterInList<T>(T instance) where T : UnityEngine.Object
        {
            if (instance == null) return;
            var t = typeof(T);
            if (!Lists.TryGetValue(t, out var list))
            {
                list = new List<UnityEngine.Object>(16);
                Lists[t] = list;
            }
            if (!list.Contains(instance))
                list.Add(instance);
        }

        public static void UnregisterFromList<T>(T instance) where T : UnityEngine.Object
        {
            if (instance == null) return;
            if (Lists.TryGetValue(typeof(T), out var list))
                list.Remove(instance);
        }

        public static T Get<T>(bool includeInactive = true) where T : UnityEngine.Object
        {
            var t = typeof(T);
            if (Singles.TryGetValue(t, out var cached) && cached != null)
                return (T)cached;

            T found = UnityEngine.Object.FindAnyObjectByType<T>(includeInactive ? FindObjectsInactive.Include : FindObjectsInactive.Exclude);
            if (found != null)
                Singles[t] = found;
            return found;
        }

        public static T[] GetAll<T>(bool includeInactive = true) where T : UnityEngine.Object
        {
            var t = typeof(T);
            if (Lists.TryGetValue(t, out var list) && list.Count > 0)
            {
                int valid = 0;
                for (int i = list.Count - 1; i >= 0; i--)
                {
                    if (list[i] == null) list.RemoveAt(i);
                    else valid++;
                }
                if (valid > 0)
                {
                    var arr = new T[valid];
                    for (int i = 0; i < valid; i++) arr[i] = (T)list[i];
                    return arr;
                }
            }

            T[] found = UnityEngine.Object.FindObjectsByType<T>(
                includeInactive ? FindObjectsInactive.Include : FindObjectsInactive.Exclude,
                FindObjectsSortMode.None);
            if (found != null && found.Length > 0)
            {
                if (!Lists.TryGetValue(t, out var cache))
                {
                    cache = new List<UnityEngine.Object>(found.Length);
                    Lists[t] = cache;
                }
                cache.Clear();
                for (int i = 0; i < found.Length; i++)
                    if (found[i] != null) cache.Add(found[i]);
            }
            return found ?? Array.Empty<T>();
        }
    }
}
