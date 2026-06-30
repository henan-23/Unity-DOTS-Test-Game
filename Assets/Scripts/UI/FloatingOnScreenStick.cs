using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.Layouts;
using UnityEngine.InputSystem.OnScreen;

/// <summary>
/// 浮动虚拟摇杆：手指按下时出现在触点位置，拖动控制方向，抬起后隐藏。
/// 继承自 OnScreenStick，自动映射到 InputAction 的 Gamepad/leftStick。
/// 仅在移动端平台激活，编辑器中模拟触摸时也可使用。
///
/// 重要：本脚本通过 CanvasGroup.alpha 控制视觉显隐，而不是 SetActive。
/// 因为脚本挂在摇杆背景 GameObject 上，如果 SetActive(false) 会禁用自身，
/// 导致 EventSystem 不再分发触摸事件，摇杆永远无法再显示。
/// </summary>
[AddComponentMenu("Input/Floating On-Screen Stick")]
public class FloatingOnScreenStick : OnScreenStick, IPointerDownHandler, IDragHandler, IPointerUpHandler
{
    [Header("浮动摇杆设置")]
    [SerializeField] private RectTransform _joystickBackground;
    [SerializeField] private RectTransform _joystickHandle;

    [Tooltip("摇杆手柄可移动的最大半径（像素）")]
    [SerializeField] private float _movementRange = 80f;

    [Tooltip("非移动端平台是否也显示摇杆")]
    [SerializeField] private bool _showOnNonMobile = false;

    private Canvas _parentCanvas;
    private RectTransform _canvasRect;
    private Vector2 _startPos;
    private bool _isDragging;

    /// <summary>
    /// 用于控制摇杆视觉元素的显隐，Awake 中自动获取或添加到 _joystickBackground 上。
    /// 使用 alpha 而非 SetActive，确保 GameObject 始终激活以接收触摸事件。
    /// </summary>
    private CanvasGroup _visualCanvasGroup;

    private void Awake()
    {
        // 在非移动端直接禁用整个 GameObject（非移动端不需要虚拟手柄）
        if (!IsMobilePlatform() && !_showOnNonMobile)
        {
            gameObject.SetActive(false);
            return;
        }

        _parentCanvas = GetComponentInParent<Canvas>();
        if (_parentCanvas != null)
            _canvasRect = _parentCanvas.GetComponent<RectTransform>();

        // 在摇杆背景上获取或添加 CanvasGroup，用于控制视觉显隐
        if (_joystickBackground != null)
        {
            _visualCanvasGroup = _joystickBackground.GetComponent<CanvasGroup>();
            if (_visualCanvasGroup == null)
                _visualCanvasGroup = _joystickBackground.gameObject.AddComponent<CanvasGroup>();
        }

        // 初始状态隐藏摇杆视觉元素（但 GameObject 保持激活，继续接收事件）
        SetJoystickVisible(false);
    }

    /// <summary>
    /// 手指按下：在触点位置显示摇杆
    /// </summary>
    public new void OnPointerDown(PointerEventData eventData)
    {
        _isDragging = true;

        // 将屏幕坐标转为 Canvas 本地坐标
        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            _canvasRect, eventData.position, eventData.pressEventCamera, out var localPos
        );

        // 移动摇杆背景到触点位置
        if (_joystickBackground != null)
        {
            _joystickBackground.anchoredPosition = localPos;
        }

        _startPos = eventData.position;
        SetJoystickVisible(true);

        // 调用基类处理
        base.OnPointerDown(eventData);
    }

    /// <summary>
    /// 手指拖动：更新摇杆手柄位置
    /// </summary>
    public new void OnDrag(PointerEventData eventData)
    {
        if (!_isDragging)
            return;

        var delta = eventData.position - _startPos;
        var clampedDelta = Vector2.ClampMagnitude(delta, _movementRange);

        // 更新手柄位置
        if (_joystickHandle != null)
        {
            _joystickHandle.anchoredPosition = clampedDelta;
        }

        // 调用基类处理（更新 InputSystem 值）
        base.OnDrag(eventData);
    }

    /// <summary>
    /// 手指抬起：隐藏摇杆，重置手柄位置
    /// </summary>
    public new void OnPointerUp(PointerEventData eventData)
    {
        _isDragging = false;

        // 重置手柄到中心
        if (_joystickHandle != null)
        {
            _joystickHandle.anchoredPosition = Vector2.zero;
        }

        SetJoystickVisible(false);
        base.OnPointerUp(eventData);
    }

    /// <summary>
    /// 控制摇杆视觉元素的显隐。
    /// 使用 CanvasGroup.alpha 而非 SetActive，确保 GameObject 始终激活以接收事件。
    /// </summary>
    private void SetJoystickVisible(bool visible)
    {
        if (_visualCanvasGroup == null)
            return;

        _visualCanvasGroup.alpha = visible ? 1f : 0f;
        // 注意：不修改 blocksRaycasts，保持默认值 true，
        // 这样即使视觉上不可见，触摸区域仍然可以接收事件
    }

    /// <summary>
    /// 判断当前是否为移动端平台
    /// </summary>
    private static bool IsMobilePlatform()
    {
#if UNITY_EDITOR
        // 编辑器中通过 Remote 或模拟触摸时也可使用
        return UnityEditor.EditorUserBuildSettings.activeBuildTarget == UnityEditor.BuildTarget.Android
            || UnityEditor.EditorUserBuildSettings.activeBuildTarget == UnityEditor.BuildTarget.iOS;
#elif UNITY_ANDROID || UNITY_IOS
        return true;
#else
        return false;
#endif
    }
}
