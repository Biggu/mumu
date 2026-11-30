using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;

namespace mumu
{
    /// <summary>
    /// ブロックのギミックの見た目（上面の矢印・まがる・まっすぐ・ワープ・こわれる橋、立っている扉、浮かぶほね・カギ）。大きさ・位置・動きの数値は GimmickSetting
    /// </summary>
    public class BlockGimmickView
    {
        private readonly CancellationToken destroyToken;
        private readonly BlockFloatingItems floating;
        private Transform visualRoot = null;
        private GameObject lineRoot = null;

        /// <summary>上面に寝かせたギミックのアイコン（やじるし・まがる・まっすぐ・ワープ・こわれる橋）</summary>
        private Image routeIcon = null;
        /// <summary>上面にかぶせる霧（経路が近づくと消える）</summary>
        private Image fogIcon = null;
        /// <summary>立っている扉</summary>
        private Image gateIcon = null;
        /// <summary>扉の種類の設定（大きさ・位置の基準）</summary>
        private GimmickIconEntry gateEntry = null;
        /// <summary>扉の縦の倍率（開閉の演出で変わる。設定の倍率に掛ける）</summary>
        private float gateScaleY = 1f;
        private bool isGateOpen = false;
        private CancellationTokenSource gateCts = null;
        private CancellationTokenSource crumbleCts = null;

        /// <summary>
        /// 停止のためのトークンを受け取る
        /// </summary>
        /// <param name="_destroyToken"></param>
        public BlockGimmickView(CancellationToken _destroyToken)
        {
            destroyToken = _destroyToken;
            floating = new BlockFloatingItems(_destroyToken);
        }

        /// <summary>上面のアイコンがあるか（こわれる橋の判定用）</summary>
        public bool HasRouteIcon => routeIcon != null;

        /// <summary>
        /// ギミックの見た目を作る（上面に寝かせるもの・立てるもの・浮かべるもの）
        /// </summary>
        /// <param name="_subTypes"></param>
        /// <param name="_visualRoot"></param>
        /// <param name="_lineRoot"></param>
        /// <param name="_sortIndex"></param>
        public void Build(System.Collections.Generic.IReadOnlyList<eBlockSubType> _subTypes, Transform _visualRoot, GameObject _lineRoot, int _sortIndex)
        {
            visualRoot = _visualRoot;
            lineRoot = _lineRoot;
            GimmickSetting setting = GimmickSetting.Current;

            eBlockSubType exclusive = GimmickUtility.GetExclusive(_subTypes);
            int color = GimmickUtility.GetColorIndex(exclusive);
            if (GimmickUtility.IsRoute(exclusive))
            {
                string routeSprite = GimmickUtility.IsOneWay(exclusive) ? "gimmick_oneway" : GimmickUtility.IsArrow(exclusive) ? "gimmick_arrow" : (exclusive == eBlockSubType.Turn ? "gimmick_turn" : "gimmick_straight");
                // turn, straight and one-way are 2D (upright) signs; arrows lie on the top face
                bool isUpright = exclusive == eBlockSubType.Turn || exclusive == eBlockSubType.Straight || GimmickUtility.IsOneWay(exclusive);
                Image icon = isUpright ? createUprightIcon(routeSprite, Color.white, exclusive) : createPlaneIcon(routeSprite, Color.white, exclusive);
                if (GimmickUtility.IsArrow(exclusive))
                {
                    icon.rectTransform.localRotation = Quaternion.Euler(0f, 0f, GridUtility.GetPlaneAngle(GimmickUtility.GetArrowDirection(exclusive)));
                }
                routeIcon = icon;
            }
            else if (GimmickUtility.IsWarpIn(exclusive) || GimmickUtility.IsWarpOut(exclusive))
            {
                // ワープは2D（立った）で、色は GimmickUtility.Colors で付ける。出口は入口と同じ絵を薄く出す
                Color warpColor = GimmickUtility.Colors[color];
                if (GimmickUtility.IsWarpOut(exclusive))
                {
                    warpColor.a = setting.WarpOutAlpha;
                }
                routeIcon = createUprightIcon("gimmick_warp_in", warpColor, exclusive);
            }
            else if (exclusive == eBlockSubType.Crumble)
            {
                // こわれる橋はハンマーを2D（浮かぶ）で置く
                routeIcon = createUprightIcon("gimmick_crumble", Color.white, exclusive);
            }
            else if (GimmickUtility.IsGate(exclusive))
            {
                // 扉は立てて置く（大きさ・位置は種類の設定）
                gateEntry = setting.Find(exclusive);
                gateScaleY = 1f;
                gateIcon = GimmickSprites.CreateImage("gate", visualRoot, "gimmick_gate", gateEntry.Size);
                gateIcon.color = GimmickUtility.Colors[color];
                // 浮かぶ（カギと同じ）ので、絵の中心を置く
                gateIcon.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                gateEntry.ApplyTransform(gateIcon.rectTransform);
            }

            eBlockSubType key = GimmickUtility.GetKey(_subTypes);
            eBlockSubType treasure = GimmickUtility.GetTreasure(_subTypes);
            bool hasTreasure = treasure != eBlockSubType.None;
            if (hasTreasure)
            {
                string sprite = "gimmick_treasure" + (treasure - eBlockSubType.Treasure1 + 1);
                floating.Add("treasure", sprite, setting.Find(treasure), Color.white, key != eBlockSubType.None ? -setting.FloatingSpacing : 0f, _sortIndex, visualRoot);
            }
            if (key != eBlockSubType.None)
            {
                floating.Add("key", "gimmick_key", setting.Find(key), GimmickUtility.Colors[GimmickUtility.GetColorIndex(key)], hasTreasure ? setting.FloatingSpacing : 0f, _sortIndex, visualRoot);
            }

            // スイッチはカギと同じく浮かべる（同じマスにカギがある時は置かない想定）
            eBlockSubType sw = GimmickUtility.GetSwitch(_subTypes);
            if (sw != eBlockSubType.None)
            {
                floating.Add("switch", "gimmick_switch", setting.Find(sw), GimmickUtility.Colors[GimmickUtility.GetColorIndex(sw)], 0f, _sortIndex, visualRoot);
            }

            // 霧は上面に被せる（最初は隠す。経路が近づいたら SetFogged で消す）
            eBlockSubType fog = GimmickUtility.GetFog(_subTypes);
            if (fog != eBlockSubType.None)
            {
                fogIcon = createPlaneIcon("gimmick_fog", Color.white, fog);
            }
        }

        /// <summary>
        /// 霧を出す・消す（経路が近づくと消える）
        /// </summary>
        /// <param name="_isFogged"></param>
        public void SetFogged(bool _isFogged)
        {
            if (fogIcon == null || fogIcon.gameObject.activeSelf == _isFogged)
            {
                return;
            }
            fogIcon.gameObject.SetActive(_isFogged);
        }

        /// <summary>
        /// 経路に乗ったか（拾うものの演出に使う）
        /// </summary>
        /// <param name="_isPassed"></param>
        /// <param name="_passedTime"></param>
        public void SetPassed(bool _isPassed, float _passedTime)
        {
            floating.SetPassed(_isPassed, _passedTime);
        }

        /// <summary>
        /// ギミックのアイコンを跳ねさせる（進めなかった時）
        /// </summary>
        public void Punch()
        {
            Image target = routeIcon != null ? routeIcon : gateIcon;
            if (target != null)
            {
                GimmickSetting setting = GimmickSetting.Current;
                CommonUtility.Punch(target.transform, setting.GimmickPunchAmount, setting.GimmickPunchDuration, destroyToken);
            }
        }

        /// <summary>
        /// 扉の開け閉め（開くと柵が倒れる）
        /// </summary>
        /// <param name="_isOpen"></param>
        public void SetGateOpen(bool _isOpen)
        {
            if (gateIcon == null || isGateOpen == _isOpen)
            {
                return;
            }
            isGateOpen = _isOpen;
            fallGateAsync(_isOpen).Forget();
        }

        /// <summary>
        /// 扉を倒す（開く）・起こす（閉じる）。倒れきってから跳ねさせる
        /// </summary>
        /// <param name="_isOpen"></param>
        private async UniTaskVoid fallGateAsync(bool _isOpen)
        {
            GimmickSetting setting = GimmickSetting.Current;
            CancellationToken token = TokenUtility.Restart(ref gateCts, destroyToken);
            RectTransform rect = gateIcon.rectTransform;
            float fromScaleY = gateScaleY;
            float fromAlpha = gateIcon.color.a;
            float toScaleY = _isOpen ? setting.GateOpenScaleY : 1f;
            float toAlpha = _isOpen ? setting.GateOpenAlpha : 1f;
            float startTime = Time.unscaledTime;

            for (float t = 0f; t < 1f; t = (Time.unscaledTime - startTime) / setting.GateFallDuration)
            {
                // 最初は遅く、後半は速く倒れる
                float e = t * t * (3f - 2f * t);
                setGate(rect, Mathf.Lerp(fromScaleY, toScaleY, e), Mathf.Lerp(fromAlpha, toAlpha, e));
                if (await UniTask.Yield(PlayerLoopTiming.Update, token).SuppressCancellationThrow())
                {
                    return;
                }
            }
            setGate(rect, toScaleY, toAlpha);

            if (_isOpen)
            {
                // 倒れた後の大きさを基準に跳ねさせる
                CommonUtility.Punch(rect, rect.localScale, setting.GimmickPunchAmount, setting.GimmickPunchDuration, destroyToken);
            }
        }

        /// <summary>
        /// 扉の縦の倍率と濃さを入れる（倍率は設定の大きさに掛ける）
        /// </summary>
        /// <param name="_rect"></param>
        /// <param name="_scaleY"></param>
        /// <param name="_alpha"></param>
        private void setGate(RectTransform _rect, float _scaleY, float _alpha)
        {
            gateScaleY = _scaleY;
            _rect.localScale = new Vector3(gateEntry.Scale.x, gateEntry.Scale.y * _scaleY, 1f);
            Color color = gateIcon.color;
            color.a = _alpha;
            gateIcon.color = color;
        }

        /// <summary>
        /// こわれる橋の板を落とす（アイコンは薄くして消す）
        /// </summary>
        public void Crumble()
        {
            GimmickSetting setting = GimmickSetting.Current;
            UiTween.MoveFade(routeIcon.rectTransform, routeIcon, new Vector2(0f, -setting.CrumbleFall), setting.CrumbleDuration, TokenUtility.Restart(ref crumbleCts, destroyToken)).Forget();
            routeIcon = null;
        }

        /// <summary>
        /// 動いている演出を止める
        /// </summary>
        public void Cancel()
        {
            TokenUtility.Cancel(ref crumbleCts);
            TokenUtility.Cancel(ref gateCts);
            floating.Cancel();
        }

        /// <summary>
        /// 2D（立った）のアイコンを色を付けて作る（上面には寝かせない）。大きさ・倍率・位置は種類の設定
        /// </summary>
        /// <param name="_sprite"></param>
        /// <param name="_color"></param>
        /// <param name="_type"></param>
        private Image createUprightIcon(string _sprite, Color _color, eBlockSubType _type)
        {
            GimmickIconEntry entry = GimmickSetting.Current.Find(_type);
            Image icon = GimmickSprites.CreateImage("routeIcon", visualRoot, _sprite, entry.Size);
            icon.color = _color;
            entry.ApplyTransform(icon.rectTransform);
            return icon;
        }

        /// <summary>
        /// 上面に寝かせたアイコン（経路の線と同じ平面、線より下に描く）。大きさ・倍率・位置は種類の設定
        /// </summary>
        /// <param name="_sprite"></param>
        /// <param name="_color"></param>
        /// <param name="_type"></param>
        /// <param name="_isAnimated"></param>
        private Image createPlaneIcon(string _sprite, Color _color, eBlockSubType _type, bool _isAnimated = true)
        {
            GimmickIconEntry entry = GimmickSetting.Current.Find(_type);
            var plane = new GameObject("gimmickPlane", typeof(RectTransform));
            var planeRect = (RectTransform)plane.transform;
            var lineRect = (RectTransform)lineRoot.transform;
            planeRect.SetParent(lineRect.parent, false);
            planeRect.SetSiblingIndex(lineRect.GetSiblingIndex());
            planeRect.anchorMin = lineRect.anchorMin;
            planeRect.anchorMax = lineRect.anchorMax;
            planeRect.anchoredPosition = lineRect.anchoredPosition;
            planeRect.localScale = lineRect.localScale;
            planeRect.sizeDelta = Vector2.zero;

            Image icon = GimmickSprites.CreateImage("routeIcon", planeRect, _sprite, entry.Size, _isAnimated);
            icon.color = _color;
            entry.ApplyTransform(icon.rectTransform);
            return icon;
        }
    }
}
