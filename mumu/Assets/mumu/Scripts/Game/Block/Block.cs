using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

namespace mumu
{
    /// <summary>
    /// マップ1マスのブロック。見た目の部品（土台・道・パグ・ギミック・★・揺れ）を持つ。外からは公開メソッドだけを使う
    /// </summary>
    public class Block : MonoBehaviour
    {
        /// <summary>体の子オブジェクト名</summary>
        public const string BodyName = "body";
        /// <summary>ドラッグ・長押しで道を出している間の色（画像に掛ける。無ければ null）</summary>
        private Color? previewTint = null;


        /// <summary>ブロック画像</summary>
        [SerializeField]
        private Image image;
        /// <summary>マスの経路画像（通ったマスは通常色、通れないブロックは暗い色）</summary>
        [SerializeField]
        private Image cellPathImage;
        /// <summary>ブロックの上のデコ画像（通れないブロックの岩・木など）</summary>
        [SerializeField]
        private Image deco;
        /// <summary>デコの薄さ用（初めて使う時に付けて、使い回す）</summary>
        private CanvasGroup decoGroup = null;
        /// <summary>ブロック全体の薄さ用（初めて使う時に付けて、使い回す）</summary>
        private CanvasGroup blockGroup = null;
        /// <summary>このブロックに出すデコ（0〜7）。-1 はデコなし（平らな土台だけ）</summary>
        private int decoChoice = -1;
        /// <summary>デコを表示してよいか（ルールで隠す時は false）</summary>
        private bool isDecoVisibleRule = true;
        /// <summary>進めない時にデコを隠しているか</summary>
        private bool isDecoHiddenByStuck = false;
        /// <summary>デコの大きさと位置を決めるテーマ（DecoSetting）</summary>
        private int decoThemeId = DecoSetting.DefaultThemeId;
        /// <summary>次に進めるブロックの上面の光る枠</summary>
        [SerializeField]
        private Image highlight;
        /// <summary>経路の親（原点は上面の中心）</summary>
        [SerializeField]
        private GameObject lineRoot;
        /// <summary>経路の道の画像（上面と同じ大きさの白い画像）</summary>
        [SerializeField]
        private Image pathImage;
        /// <summary>経路の直線</summary>
        [SerializeField]
        private Sprite pathStraight;
        /// <summary>経路の曲がり角（丸い角。右と下をつないでいる）</summary>
        [SerializeField]
        private Sprite pathRound;
        /// <summary>経路の端（前か次のどちらか片方だけ）</summary>
        [SerializeField]
        private Sprite pathEnd;
        /// <summary>Goal の目印（解放前の赤）</summary>
        [SerializeField]
        private Image redPilla;
        /// <summary>Start の目印（先端がいる間）と Goal の目印（解放後）の緑</summary>
        [SerializeField]
        private Image greenPilla;

        private RectTransform body = null;
        private eBlockType blockType = eBlockType.Empty;
        private readonly List<eBlockSubType> blockSubTypes = new List<eBlockSubType>();
        private ThemeSprites sprites = null;

        /// <summary>経路上の順番（-1 = 経路外、0 = Start）</summary>
        private int pathStep = -1;
        /// <summary>経路に初めて乗った時刻（拾う・跳ねる演出用）</summary>
        private float passedTime = float.NegativeInfinity;
        private bool isCrumbled = false;

        private BlockPathView pathView = null;
        private BlockGimmickView gimmickView = null;
        private BlockCheckpointStar checkpointStar = null;
        private BlockShake shake = null;

        /// <summary>描画順（大きいほど手前）</summary>
        public int SortIndex { get; private set; }
        /// <summary>ブロック種別</summary>
        public eBlockType BlockType => blockType;

        /// <summary>ギミック・★を置く親（body があればそこ、なければ自身）</summary>
        private Transform visualRoot => body != null ? body : transform;

        /// <summary>
        /// 初期化（見た目の部品を作り直す）
        /// </summary>
        /// <param name="_type"></param>
        /// <param name="_subTypes"></param>
        /// <param name="_sprites"></param>
        public void Setup(eBlockType _type, IReadOnlyList<eBlockSubType> _subTypes, ThemeSprites _sprites)
        {
            cancelAnimations();

            blockType = _type;
            blockSubTypes.Clear();
            blockSubTypes.AddRange(_subTypes);
            sprites = _sprites;
            body = (RectTransform)transform.Find(BodyName);
            body.anchoredPosition = new Vector2(0f, getPaddingY(_type));

            pathView = new BlockPathView(lineRoot, pathImage, pathStraight, pathRound, pathEnd, highlight, destroyCancellationToken);
            gimmickView = new BlockGimmickView(destroyCancellationToken);
            checkpointStar = new BlockCheckpointStar(destroyCancellationToken);
            shake = new BlockShake(destroyCancellationToken);

            // 入力は MapViewController で座標判定するためレイキャスト不要
            image.raycastTarget = false;
            image.color = getBaseColor();
            applyDeco();

            highlight.raycastTarget = false;
            highlight.gameObject.SetActive(false);
            lineRoot.SetActive(false);
            cellPathImage.raycastTarget = false;
            cellPathImage.gameObject.SetActive(false);
            gimmickView.Build(blockSubTypes, visualRoot, lineRoot, SortIndex);

            ApplyVisual();
        }

        /// <summary>
        /// 描画順を設定（_y が 0 は画面の上。下の行ほど後から描いて、上の行の土台を隠す）
        /// </summary>
        /// <param name="_x"></param>
        /// <param name="_y"></param>
        /// <param name="_maxX"></param>
        /// <param name="_maxY"></param>
        public void SetOrder(int _x, int _y, int _maxX, int _maxY)
        {
            SortIndex = _y * _maxX + _x;
        }

        /// <summary>
        /// 経路上の順番を設定
        /// </summary>
        /// <param name="_step"></param>
        public void SetPathStep(int _step)
        {
            if (pathStep == _step)
            {
                return;
            }

            bool isPassed = pathStep < 0 && _step >= 0;
            pathStep = _step;
            ApplyVisual();
            if (isPassed)
            {
                passedTime = Time.unscaledTime;
            }
            gimmickView.SetPassed(pathStep >= 0, passedTime);
            checkpointStar.SetPassed(pathStep >= 0, passedTime);
        }

        /// <summary>
        /// Start・Goal の目印を反映（クリア後は隠す）
        /// </summary>
        /// <param name="_isHead"></param>
        /// <param name="_isGoalUnlocked"></param>
        /// <param name="_isFinished"></param>
        public void SetPills(bool _isHead, bool _isGoalUnlocked, bool _isFinished)
        {
            bool isGoalBlock = blockType == eBlockType.Goal;
            greenPilla.gameObject.SetActive(!_isFinished && ((blockType == eBlockType.Start && _isHead) || (isGoalBlock && _isGoalUnlocked)));
            redPilla.gameObject.SetActive(!_isFinished && isGoalBlock && !_isGoalUnlocked);
        }

        /// <summary>
        /// 通ったマスの経路画像（通った時だけ出す。先端も通ったマスに含む）
        /// </summary>
        /// <param name="_cell"></param>
        /// <param name="_themeId"></param>
        /// <param name="_isWalked"></param>
        public void SetWalkedPath(Vector2Int _cell, int _themeId, Func<Vector2Int, bool> _isWalked)
        {
            // 通れないブロックと橋は経路の線を出さない（橋の絵が道になる）
            if (BlockTypeUtility.IsObstruct(blockType) || blockType == eBlockType.Bridge)
            {
                return;
            }
            bool isShown = pathStep >= 0;
            cellPathImage.gameObject.SetActive(isShown);
            if (isShown)
            {
                BlockPathFace.Apply(cellPathImage, _themeId, _cell, _isWalked);
                cellPathImage.color = Color.white;
            }
        }

        /// <summary>
        /// 通れないブロックの経路画像（周りの仲間とつながる時だけ。デコより下に出す）
        /// </summary>
        /// <param name="_cell"></param>
        /// <param name="_themeId"></param>
        /// <param name="_isMember"></param>
        public void SetObstructPath(Vector2Int _cell, int _themeId, Func<Vector2Int, bool> _isMember)
        {
            bool isShown = BlockPathFace.HasConnection(_cell, _isMember);
            cellPathImage.gameObject.SetActive(isShown);
            if (!isShown)
            {
                return;
            }

            BlockPathFace.Apply(cellPathImage, _themeId, _cell, _isMember);
            cellPathImage.color = BlockColorSetting.Current.ObstructPathColor;
            cellPathImage.transform.SetSiblingIndex(image.transform.GetSiblingIndex() + 1);
        }

        /// <summary>
        /// 次に進めるブロックの光る枠
        /// </summary>
        /// <param name="_isVisible"></param>
        public void SetHighlight(bool _isVisible)
        {
            pathView.SetHighlight(_isVisible);
        }

        /// <summary>
        /// 光る枠を指定の色で出す・消す（Long Pressの道の色）
        /// </summary>
        /// <param name="_isVisible"></param>
        /// <param name="_color"></param>
        public void SetHighlight(bool _isVisible, Color _color)
        {
            pathView.SetHighlight(_isVisible, _color);
        }

        /// <summary>
        /// Long Pressの道を線で出す
        /// </summary>
        /// <param name="_color"></param>
        /// <param name="_toPrevious"></param>
        /// <param name="_toNext"></param>
        public void SetPreviewLine(Color _color, Vector2Int _toPrevious, Vector2Int _toNext)
        {
            pathView.SetPreviewLine(_color, _toPrevious, _toNext);
        }

        /// <summary>
        /// Long Pressの線を外す
        /// </summary>
        public void ClearPreviewLine()
        {
            pathView.ClearPreviewLine();
        }

        /// <summary>
        /// 多く戻る時に消える道を赤く出す
        /// </summary>
        /// <param name="_isVisible"></param>
        public void SetRewindPreview(bool _isVisible)
        {
            pathView.SetRewindPreview(_isVisible);
        }

        /// <summary>
        /// 経路の線（前後のブロックへの方向、zero でその側なし）
        /// </summary>
        /// <param name="_isOnPath"></param>
        /// <param name="_toPrevious"></param>
        /// <param name="_toNext"></param>
        public void SetLine(bool _isOnPath, Vector2Int _toPrevious, Vector2Int _toNext)
        {
            bool hasPaw = blockType != eBlockType.Start && blockType != eBlockType.Goal;
            pathView.SetLine(_isOnPath, _toPrevious, _toNext, hasPaw, pathStep);
        }

        /// <summary>
        /// ヒントの線（経路の外のマスだけ）
        /// </summary>
        /// <param name="_isHint"></param>
        /// <param name="_toPrevious"></param>
        /// <param name="_toNext"></param>
        public void SetHint(bool _isHint, Vector2Int _toPrevious, Vector2Int _toNext)
        {
            pathView.SetHint(_isHint, _toPrevious, _toNext);
        }

        /// <summary>
        /// チェックポイント（★）を設定（初めて付いた時に作る）
        /// </summary>
        /// <param name="_number"></param>
        /// <param name="_pugId"></param>
        public void SetCheckpoint(int _number, int _pugId)
        {
            ApplyVisual();

            if (_number > 0 && !checkpointStar.IsCreated)
            {
                checkpointStar.Create(visualRoot, SortIndex, _pugId);
            }
            checkpointStar.SetVisible(_number > 0);
        }

        /// <summary>
        /// 横揺れ演出
        /// </summary>
        public void PlayShake()
        {
            shake.Play(body);
        }

        /// <summary>
        /// ギミックのアイコンを跳ねさせる（進めなかった時）
        /// </summary>
        public void PunchGimmick()
        {
            gimmickView.Punch();
        }

        /// <summary>
        /// 扉の開け閉め（開くと柵が倒れる）
        /// </summary>
        /// <param name="_isOpen"></param>
        public void SetGateOpen(bool _isOpen)
        {
            gimmickView.SetGateOpen(_isOpen);
        }

        /// <summary>
        /// 霧をかける（経路が近づくと消える）
        /// </summary>
        /// <param name="_isFogged"></param>
        public void SetFogged(bool _isFogged)
        {
            gimmickView.SetFogged(_isFogged);
        }

        /// <summary>
        /// こわれる橋の状態（壊れると板が落ちてブロックが暗くなる）
        /// </summary>
        /// <param name="_isCrumbled"></param>
        public void SetCrumbled(bool _isCrumbled)
        {
            if (!gimmickView.HasRouteIcon || !blockSubTypes.Contains(eBlockSubType.Crumble) || isCrumbled == _isCrumbled)
            {
                return;
            }

            isCrumbled = _isCrumbled;
            image.color = getBaseColor();
            if (_isCrumbled)
            {
                gimmickView.Crumble();
                PlayShake();
            }
        }

        /// <summary>
        /// デコを薄くする（ドラッグ・長押しの目標の近く）。外すと元に戻す
        /// </summary>
        /// <param name="_isFaded"></param>
        public void SetDecoFaded(bool _isFaded)
        {
            if (decoGroup == null)
            {
                decoGroup = deco.gameObject.GetOrAddComponent<CanvasGroup>();
            }
            decoGroup.alpha = _isFaded ? BlockColorSetting.Current.StuckDimAlpha : 1f;
        }

        /// <summary>
        /// デコの表示切り替え
        /// </summary>
        /// <param name="_isVisible"></param>
        public void SetDecoVisible(bool _isVisible)
        {
            isDecoVisibleRule = _isVisible;
            applyDecoActive();
        }

        /// <summary>
        /// 進めない時の見た目（道以外は薄くしてデコを隠し、道の上は赤くする）
        /// </summary>
        /// <param name="_isStuck"></param>
        /// <param name="_isWalked"></param>
        public void SetStuckLook(bool _isStuck, bool _isWalked)
        {
            if (blockGroup == null)
            {
                blockGroup = gameObject.GetOrAddComponent<CanvasGroup>();
            }
            blockGroup.alpha = _isStuck && !_isWalked ? BlockColorSetting.Current.StuckDimAlpha : 1f;
            isDecoHiddenByStuck = _isStuck;
            applyDecoActive();
            pathView.SetStuckRed(_isStuck && _isWalked);
            if (_isWalked)
            {
                cellPathImage.color = _isStuck ? BlockColorSetting.Current.StuckPathColor : Color.white;
            }
        }

        /// <summary>
        /// デコの表示（ルールで隠す時と、進めない時に隠す時の両方を見る）
        /// </summary>
        private void applyDecoActive()
        {
            deco.gameObject.SetActive(isDecoVisibleRule && !isDecoHiddenByStuck && decoChoice >= 0);
        }

        /// <summary>
        /// デコの番号と、そのテーマ（大きさ・位置は DecoSetting）を決める（Setup より前に呼ぶ。-1 でデコなし）
        /// </summary>
        /// <param name="_themeId"></param>
        /// <param name="_index"></param>
        public void SetDecoChoice(int _themeId, int _index)
        {
            decoThemeId = _themeId;
            decoChoice = _index;
        }

        /// <summary>
        /// 破棄時に演出を止める
        /// </summary>
        private void OnDestroy()
        {
            cancelAnimations();
        }

        /// <summary>
        /// 動いている演出をすべて止める
        /// </summary>
        private void cancelAnimations()
        {
            pathView?.Cancel();
            gimmickView?.Cancel();
            checkpointStar?.Cancel();
            shake?.Cancel();
        }

        /// <summary>
        /// 種類ごとの上げる量（MapLayoutSetting）
        /// </summary>
        /// <param name="_type"></param>
        private static float getPaddingY(eBlockType _type)
        {
            MapLayoutSetting setting = MapLayoutSetting.Current;
            if (BlockTypeUtility.IsObstruct(_type))
            {
                return setting.ObstructPaddingY;
            }
            switch (_type)
            {
                case eBlockType.Water:
                    return setting.WaterPaddingY;
                case eBlockType.Bridge:
                    return setting.BridgePaddingY;
                default:
                    return setting.BlockPaddingY;
            }
        }

        /// <summary>
        /// 画像を反映
        /// </summary>
        public void ApplyVisual()
        {
            if (blockType == eBlockType.Empty)
            {
                gameObject.SetActive(false);
                return;
            }

            gameObject.SetActive(true);
            image.sprite = getSprite();
            image.color = getBaseColor();
        }

        /// <summary>
        /// ブロックの種類の色（壊れた橋はくすませる）。道を出している間は、その色を掛ける
        /// </summary>
        private Color getBaseColor()
        {
            BlockColorSetting colors = BlockColorSetting.Current;
            Color tint = isCrumbled ? colors.CrumbledTint : colors.GetTint(blockType);
            if (GimmickUtility.GetExclusive(blockSubTypes) != eBlockSubType.None)
            {
                tint *= colors.GimmickBlockTint;
            }
            return previewTint.HasValue ? tint * previewTint.Value : tint;
        }

        /// <summary>
        /// ドラッグ・長押しで道を出したマスの色（null で元に戻す）
        /// </summary>
        /// <param name="_color"></param>
        public void SetPreviewTint(Color? _color)
        {
            previewTint = _color;
            image.color = getBaseColor();
        }

        /// <summary>
        /// デコの番号（decoChoice）があればデコを表示
        /// </summary>
        private void applyDeco()
        {
            int decoIndex = decoChoice;
            deco.raycastTarget = false;
            applyDecoActive();
            if (decoIndex < 0)
            {
                return;
            }

            Sprite sprite = sprites.GetDeco(decoIndex);
            deco.sprite = sprite;

            // 大きさと位置は枠のデコと同じ DecoSetting（テーマごと・デコの番号ごと）
            DecoEntry setting = DecoSetting.Current.Get(decoThemeId, decoIndex);
            deco.SetNativeSize();
            RectTransform rect = deco.rectTransform;
            applyTransform(rect, setting.Deco);

            // 土台（base）より前に出す。土台が不透明でデコが隠れないように
            deco.transform.SetAsLastSibling();
        }

        /// <summary>
        /// 大きさ（倍率）と位置（マップの単位）を当てる
        /// </summary>
        /// <param name="_rect"></param>
        /// <param name="_transform"></param>
        private static void applyTransform(RectTransform _rect, DecoTransform _transform)
        {
            _rect.localScale = new Vector3(_transform.Scale.x, _transform.Scale.y, 1f);
            _rect.anchoredPosition = _transform.Position;
        }

        /// <summary>
        /// 表示する画像
        /// </summary>
        private Sprite getSprite()
        {
            switch (blockType)
            {
                case eBlockType.Water:
                    return sprites.Water;
                case eBlockType.Bridge:
                    return sprites.Bridge;
                default:
                    return sprites.Untouched;
            }
        }
    }
}

