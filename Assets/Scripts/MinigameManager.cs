using System;
using System.Collections.Generic;
using UnityEngine;

public class MinigameManager : MonoBehaviour
{
    public static MinigameManager Instance { get; private set; }

    public event Action<BaseMinigame> OnMinigameOpened;
    public event Action<BaseMinigame> OnMinigameClosed;

    public BaseMinigame ActiveMinigame { get; private set; }
    public bool IsMinigameActiveBool => ActiveMinigame != null;

    [SerializeField] private List<BaseMinigame> _registeredMinigames = new List<BaseMinigame>();

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        foreach (BaseMinigame minigame in _registeredMinigames)
        {
            if (minigame == null) continue;
            minigame.ResetMinigame();
            minigame.SetVisible(false);
        }
    }

    public void RegisterMinigame(BaseMinigame minigame)
    {
        if (minigame == null || _registeredMinigames.Contains(minigame)) return;

        _registeredMinigames.Add(minigame);
        minigame.ResetMinigame();
        minigame.SetVisible(false);
    }

    public BaseMinigame GetMinigame(Type minigameType)
    {
        if (minigameType == null) return null;

        foreach (BaseMinigame minigame in _registeredMinigames)
        {
            if (minigame != null && minigameType.IsInstanceOfType(minigame))
            {
                return minigame;
            }
        }
        return null;
    }

    public bool IsMinigameActive(Type minigameType)
    {
        return minigameType != null &&
               ActiveMinigame != null &&
               minigameType.IsInstanceOfType(ActiveMinigame);
    }

    public bool IsMinigameInteractive(Type minigameType)
    {
        if (!IsMinigameActive(minigameType)) return false;

        if (ActiveMinigame.TryGetComponent(out CanvasGroup canvasGroup))
        {
            return canvasGroup.alpha > 0.001f && canvasGroup.interactable;
        }

        return ActiveMinigame.gameObject.activeInHierarchy;
    }

    public bool OpenMinigame(BaseMinigame minigame)
    {
        if (minigame == null) return false;

        if (ActiveMinigame != null && ActiveMinigame != minigame)
        {
            CloseMinigame(ActiveMinigame);
        }

        if (!_registeredMinigames.Contains(minigame))
        {
            _registeredMinigames.Add(minigame);
        }

        ActiveMinigame = minigame;
        minigame.ResetMinigame();
        minigame.SetVisible(true);
        minigame.OnOpened();

        OnMinigameOpened?.Invoke(minigame);
        return true;
    }

    public bool OpenMinigame(Type minigameType, Action<BaseMinigame> onConfigure = null)
    {
        BaseMinigame minigame = GetMinigame(minigameType);
        if (minigame == null) return false;

        if (!OpenMinigame(minigame)) return false;

        onConfigure?.Invoke(minigame);
        return true;
    }

    public void CloseMinigame(BaseMinigame minigame = null)
    {
        BaseMinigame target = minigame != null ? minigame : ActiveMinigame;
        if (target == null) return;

        target.SetVisible(false);
        target.OnClosed();
        target.ResetMinigame();

        if (ActiveMinigame == target)
        {
            ActiveMinigame = null;
        }

        OnMinigameClosed?.Invoke(target);
    }
}