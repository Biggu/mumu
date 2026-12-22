#if UNITY_EDITOR
using System;
using UnityEngine;
using UnityEngine.UI;

namespace mumu
{
    /// <summary>
    /// デバッグメニューの画面（全画面。D キーで開閉）。項目と操作は DebugTools。エディタ専用
    /// </summary>
    public class DebugOverlay : MonoBehaviour
    {
        private const int SortingOrder = 10000;
        private const int Columns = 2;
        private const float ButtonWidth = 520f;
        private const float ButtonHeight = 120f;
        private const float Spacing = 20f;
        private const float TitleHeight = 110f;
        private const float ListMargin = 30f;
        /// <summary>まとまりの題名の高さ</summary>
        private const float HeaderHeight = 80f;
        /// <summary>使う OS のフォント（先頭から探す。日本語が出る順）</summary>
        private static readonly string[] FontNames = { "Yu Gothic UI", "Meiryo", "MS Gothic", "Arial" };
        /// <summary>ボタンの Prefab（Resources から）</summary>
        private const string ButtonPrefabPath = "Prefabs/Common/debug_button";

        private GameObject panel = null;

        /// <summary>
        /// 画面を作って閉じておく
        /// </summary>
        private void Awake()
        {
            buildCanvas();
            panel.SetActive(false);
        }

        /// <summary>
        /// D キーで開閉し、キーのデバッグ操作を行う
        /// </summary>
        private void Update()
        {
            DebugTools.Update();
            if (Input.GetKeyDown(KeyCode.D))
            {
                panel.SetActive(!panel.activeSelf);
            }
        }

        /// <summary>
        /// 全画面のパネル（題名・スクロールできるボタンの一覧）を作る
        /// </summary>
        private void buildCanvas()
        {
            var canvasGo = new GameObject("DebugCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = SortingOrder;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.matchWidthOrHeight = 0.5f;

            // 全画面（黒く半透明）
            panel = new GameObject("Panel", typeof(RectTransform), typeof(Image));
            panel.transform.SetParent(canvasGo.transform, false);
            stretch((RectTransform)panel.transform, Vector2.zero, Vector2.zero);
            panel.GetComponent<Image>().color = new Color(0.05f, 0.04f, 0.03f, 0.92f);

            // 題名
            // OS のフォント（TMP のフォントアセットは使わない）
            Font font = Font.CreateDynamicFontFromOSFont(FontNames, 48);

            var titleGo = new GameObject("Title", typeof(RectTransform), typeof(Text));
            titleGo.transform.SetParent(panel.transform, false);
            var titleRect = (RectTransform)titleGo.transform;
            titleRect.anchorMin = new Vector2(0f, 1f);
            titleRect.anchorMax = Vector2.one;
            titleRect.pivot = new Vector2(0.5f, 1f);
            titleRect.offsetMin = new Vector2(0f, -TitleHeight);
            titleRect.offsetMax = Vector2.zero;
            var title = titleGo.GetComponent<Text>();
            title.font = font;
            title.text = "DEBUG  （D で閉じる）";
            title.fontSize = 48;
            title.color = Color.white;
            title.alignment = TextAnchor.MiddleCenter;

            // スクロールできる一覧
            var scrollGo = new GameObject("Scroll", typeof(RectTransform), typeof(Image), typeof(ScrollRect));
            scrollGo.transform.SetParent(panel.transform, false);
            var scrollRect = (RectTransform)scrollGo.transform;
            stretch(scrollRect, new Vector2(ListMargin, ListMargin), new Vector2(-ListMargin, -TitleHeight));
            scrollGo.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0f);

            var viewportGo = new GameObject("Viewport", typeof(RectTransform), typeof(RectMask2D));
            viewportGo.transform.SetParent(scrollGo.transform, false);
            stretch((RectTransform)viewportGo.transform, Vector2.zero, Vector2.zero);

            var contentGo = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            contentGo.transform.SetParent(viewportGo.transform, false);
            var contentRect = (RectTransform)contentGo.transform;
            contentRect.anchorMin = new Vector2(0f, 1f);
            contentRect.anchorMax = Vector2.one;
            contentRect.pivot = new Vector2(0.5f, 1f);
            contentRect.offsetMin = Vector2.zero;
            contentRect.offsetMax = Vector2.zero;

            var layout = contentGo.GetComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(10, 10, 10, 10);
            layout.spacing = Spacing;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            var fitter = contentGo.GetComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var scroll = scrollGo.GetComponent<ScrollRect>();
            scroll.viewport = (RectTransform)viewportGo.transform;
            scroll.content = contentRect;
            scroll.horizontal = false;
            scroll.vertical = true;

            GameObject buttonPrefab = ResourceManager.Instance.Load<GameObject>(ButtonPrefabPath);
            foreach (DebugGroup group in DebugTools.Groups)
            {
                createGroup(contentRect, group, font, buttonPrefab);
            }
        }

        /// <summary>
        /// 親いっぱいに広げる（左下と右上の余白を指定）
        /// </summary>
        /// <param name="_rect"></param>
        /// <param name="_min"></param>
        /// <param name="_max"></param>
        private static void stretch(RectTransform _rect, Vector2 _min, Vector2 _max)
        {
            _rect.anchorMin = Vector2.zero;
            _rect.anchorMax = Vector2.one;
            _rect.offsetMin = _min;
            _rect.offsetMax = _max;
        }

        /// <summary>
        /// 題名と、その下にボタンを並べたまとまりを作る
        /// </summary>
        /// <param name="_content"></param>
        /// <param name="_group"></param>
        /// <param name="_font"></param>
        /// <param name="_buttonPrefab"></param>
        private static void createGroup(Transform _content, DebugGroup _group, Font _font, GameObject _buttonPrefab)
        {
            var groupGo = new GameObject("Group", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            groupGo.transform.SetParent(_content, false);
            var groupLayout = groupGo.GetComponent<VerticalLayoutGroup>();
            groupLayout.spacing = Spacing;
            groupLayout.childControlWidth = true;
            groupLayout.childControlHeight = true;
            groupLayout.childForceExpandWidth = true;
            groupLayout.childForceExpandHeight = false;
            groupGo.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var headerGo = new GameObject("Header", typeof(RectTransform), typeof(Text), typeof(LayoutElement));
            headerGo.transform.SetParent(groupGo.transform, false);
            headerGo.GetComponent<LayoutElement>().preferredHeight = HeaderHeight;
            var header = headerGo.GetComponent<Text>();
            header.font = _font;
            header.text = _group.Title;
            header.fontSize = 40;
            header.color = Color.white;
            header.alignment = TextAnchor.MiddleLeft;

            var gridGo = new GameObject("Buttons", typeof(RectTransform), typeof(GridLayoutGroup), typeof(ContentSizeFitter));
            gridGo.transform.SetParent(groupGo.transform, false);
            var grid = gridGo.GetComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(ButtonWidth, ButtonHeight);
            grid.spacing = new Vector2(Spacing, Spacing);
            grid.padding = new RectOffset(10, 10, 10, 10);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = Columns;
            gridGo.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            foreach (DebugItem item in _group.Items)
            {
                createButton(gridGo.transform, item, _buttonPrefab);
            }
        }

        /// <summary>
        /// 項目1つ分のボタン（ボタンには項目の Press を登録する）
        /// </summary>
        /// <param name="_content"></param>
        /// <param name="_item"></param>
        /// <param name="_buttonPrefab"></param>
        private static void createButton(Transform _content, DebugItem _item, GameObject _buttonPrefab)
        {
            GameObject go = UnityEngine.Object.Instantiate(_buttonPrefab, _content, false);
            MumuButton button = go.GetComponent<MumuButton>();
            button.SetText(_item.Label);
            button.SetOnClick(_item.Press);
        }
    }
}
#endif
