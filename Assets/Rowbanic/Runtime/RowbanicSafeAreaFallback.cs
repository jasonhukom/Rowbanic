using UnityEngine;

namespace Rowbanic.PackTools
{
    /// <summary>Fallback only: used by RowbanicSceneBuilder when your project's SafeAreaFitter type cannot be found.</summary>
    [RequireComponent(typeof(RectTransform)), AddComponentMenu("Rowbanic/Safe Area Fallback")]
    public class RowbanicSafeAreaFallback : MonoBehaviour
    {
        Rect last; Vector2Int lastRes;
        void OnEnable() { Apply(); }
        void Update() { if (Screen.safeArea != last || lastRes.x != Screen.width || lastRes.y != Screen.height) Apply(); }
        void Apply()
        {
            var rt = (RectTransform)transform; var s = Screen.safeArea; last = s; lastRes = new Vector2Int(Screen.width, Screen.height);
            if (Screen.width <= 0 || Screen.height <= 0) return;
            rt.anchorMin = new Vector2(s.xMin / Screen.width, s.yMin / Screen.height);
            rt.anchorMax = new Vector2(s.xMax / Screen.width, s.yMax / Screen.height);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }
    }
}
