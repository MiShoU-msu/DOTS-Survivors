using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using XLua;

public abstract class UIPanel : MonoBehaviour
{
    private LuaTable _presenter;
    private LuaFunction _onShow, _onHide, _onDestroy;
    protected abstract string PresenterPath { get; }

    protected virtual void Awake()
    {
        if (!LuaManager.Instance.IsInitialized)
        {
            Debug.LogWarning($"[UIPanel] Lua not initialized when {name} Awake. " +
                           $"请确保在加载本场景前已 await LuaManager.Initialize()");
            return;
        }

        _presenter = LuaManager.Instance.Require(PresenterPath);

        if (_presenter == null)
        {
            Debug.LogError($"[UIPanel] Require failed: {PresenterPath}");
            return;
        }

        var onInit = _presenter.Get<LuaFunction>("OnInit");
        onInit?.Call(_presenter, this);
        onInit?.Dispose();

        _onShow = _presenter.Get<LuaFunction>("OnShow");
        _onHide = _presenter.Get<LuaFunction>("OnHide");
        _onDestroy = _presenter.Get<LuaFunction>("OnDestroy");

        BindUI();
    }

    protected virtual void OnEnable() => _onShow?.Call(_presenter);
    protected virtual void OnDisable() => _onHide?.Call(_presenter);

    protected virtual void OnDestroy()
    {
        UnbindUI();
        _onDestroy?.Call(_presenter);
        _onShow?.Dispose();
        _onShow = null;
        _onHide?.Dispose();
        _onHide = null;
        _onDestroy?.Dispose();
        _onDestroy = null;
        _presenter = null;
    }
    protected void DispatchUI(string evt, params object[] args)
        => LuaManager.Instance.DispatchUIEvent(evt, args);

    protected abstract void BindUI();
    protected abstract void UnbindUI();
}
