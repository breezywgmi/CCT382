using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Week 8 pattern: holds no data. Its only job is to be Raise()d to announce "something happened".
/// Listeners register with a method; the sender never knows who is listening.
/// </summary>
[CreateAssetMenu(fileName = "GameEvent", menuName = "Milestone2/Game Event")]
public class GameEventSO : ScriptableObject
{
    private readonly List<Action> listeners = new List<Action>();

    public void RegisterListener(Action listener)
    {
        if (!listeners.Contains(listener)) listeners.Add(listener);
    }

    public void UnregisterListener(Action listener)
    {
        listeners.Remove(listener);
    }

    public void Raise()
    {
        // Loop backwards so a listener can unregister itself while being called.
        for (int i = listeners.Count - 1; i >= 0; i--)
            listeners[i]();
    }
}
