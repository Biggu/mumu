using UnityEngine;

namespace mumu
{
    /// <summary>
    /// 幅を基準に拡大し、セーフエリアいっぱいに広げる（Portrait）
    /// </summary>
    public class SafeAreaManager : MonoBehaviour
    {
        private const float BaseWidth = 720f;

        /// <summary>対象（Canvas 自身の RectTransform は Canvas に制御されるため子を指定）</summary>
        [SerializeField]
        private RectTransform safeAreaTransform;

        private Canvas rootCanvas = null;
        private Rect lastSafeArea = new Rect(0, 0, 0, 0);
        private Vector2Int lastScreenSize = Vector2Int.zero;
        private float lastScaleFactor = 0f;

        /// <summary>
        /// 初期化
        /// </summary>
        private void Awake()
        {
            if (safeAreaTransform == null)
            {
                safeAreaTransform = GetComponent<RectTransform>();
            }

            if (safeAreaTransform.GetComponent<Canvas>() != null)
            {
                Debug.LogWarning("[SafeAreaManager] Canvas の RectTransform は対象にできません。子の RectTransform を指定してください。");
            }

            Canvas canvas = safeAreaTransform.GetComponentInParent<Canvas>();
            rootCanvas = canvas != null ? canvas.rootCanvas : null;

            applySafeArea();
        }

        /// <summary>
        /// 回転・解像度変更・CanvasScaler の反映に追従
        /// </summary>
        private void Update()
        {
            if (Screen.safeArea != lastSafeArea
                || Screen.width != lastScreenSize.x
                || Screen.height != lastScreenSize.y
                || !Mathf.Approximately(getScaleFactor(), lastScaleFactor))
            {
                applySafeArea();
            }
        }

        /// <summary>
        /// Canvas の拡大率
        /// </summary>
        private float getScaleFactor()
        {
            return rootCanvas != null ? rootCanvas.scaleFactor : 1f;
        }

        /// <summary>
        /// セーフエリアを反映
        /// </summary>
        private void applySafeArea()
        {
            Rect safeArea = Screen.safeArea;
            lastSafeArea = safeArea;
            lastScreenSize = new Vector2Int(Screen.width, Screen.height);
            lastScaleFactor = getScaleFactor();

            if (Screen.width <= 0 || Screen.height <= 0 || lastScaleFactor <= 0f)
            {
                return;
            }

            Vector2 anchorMin = safeArea.position;
            Vector2 anchorMax = safeArea.position + safeArea.size;

            anchorMin.x /= Screen.width;
            anchorMin.y /= Screen.height;
            anchorMax.x /= Screen.width;
            anchorMax.y /= Screen.height;

            // 幅を基準 720 に合わせて拡大し、高さはセーフエリアの高さに合わせる（拡大後の大きさがセーフエリアと一致する）
            float scale = safeArea.width / BaseWidth / lastScaleFactor;
            float spanWidth = safeArea.width / lastScaleFactor;
            float spanHeight = safeArea.height / lastScaleFactor;

            safeAreaTransform.anchorMin = anchorMin;
            safeAreaTransform.anchorMax = anchorMax;
            safeAreaTransform.pivot = new Vector2(0.5f, 0.5f);
            safeAreaTransform.localScale = Vector3.one * scale;
            safeAreaTransform.sizeDelta = new Vector2(BaseWidth - spanWidth, spanHeight / scale - spanHeight);
            safeAreaTransform.anchoredPosition = Vector2.zero;
        }
    }
}