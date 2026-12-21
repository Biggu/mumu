using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;

namespace mumu
{
    /// <summary>
    /// タイトル画面（背景にランダムなステージを表示）
    /// </summary>
    public class TitleView : ViewBase
    {
        /// <summary>背景ステージの中心のずらし量（タイトル文字を避けて下へ）</summary>
        private static readonly Vector2 StageOffset = new Vector2(0f, -70f);
        /// <summary>背景に並べる子の数</summary>
        private const int DemoCreatureCount = 10;
        /// <summary>背景に出す子のレア度の上限（1〜この値）</summary>
        private const int DemoCreatureMaxRarity = 4;

        /// <summary>背景ステージの生成（ブロックの親）</summary>
        [SerializeField]
        private MapGenerateManager generateManager = null;
        /// <summary>背景ステージの親（画面に合わせて拡大）</summary>
        private RectTransform mapGroup => (RectTransform)generateManager.transform;
        /// <summary>冒険ボタン</summary>
        [SerializeField]
        private MumuButton adventureButton = null;
        /// <summary>おさんぽボタン</summary>
        [SerializeField]
        private MumuButton strollButton = null;
        /// <summary>おにわボタン</summary>
        [SerializeField]
        private MumuButton gardenButton = null;
        /// <summary>設定ボタン</summary>
        [SerializeField]
        private MumuButton settingsButton = null;

        private MapData stageData = null;
        /// <summary>ポップアップ表示中か（重ねて開かない）</summary>
        private bool isPopupOpen = false;

        /// <summary>
        /// 初期化
        /// </summary>
        protected override async UniTask onInitView()
        {
            if (adventureButton != null)
            {
                adventureButton.SetOnClick(onClickAdventureButton);
            }
            if (strollButton != null)
            {
                strollButton.SetOnClick(onClickStrollButton);
                showStrollChances();
            }
            if (gardenButton != null)
            {
                gardenButton.SetOnClick(onClickGardenButton);
            }
            if (settingsButton != null)
            {
                settingsButton.SetOnClick(onClickSettingsButton);
            }

            SoundManager sound = SoundManager.Instance;
            if (sound != null)
            {
                sound.PlayTitleBgm();
                CommonUtility.PlaySe(eSe.BirdFly);
            }

            await setupStageAsync();
            await base.onInitView();
        }

        /// <summary>
        /// 破棄時に生成したマップデータを破棄
        /// </summary>
        private void OnDestroy()
        {
            if (stageData != null)
            {
                Destroy(stageData);
            }
        }


        /// <summary>
        /// 背景にランダムなステージを表示（操作不可）
        /// </summary>
        private async UniTask setupStageAsync()
        {
            if (generateManager == null)
            {
                return;
            }

            stageData = TitleStage.CreateRandom();
            var map = new InGameMap();
            if (!await map.InitAsync(generateManager, destroyCancellationToken, stageData))
            {
                return;
            }

            map.ShowDemoCreatures(DemoCreatureCount, DemoCreatureMaxRarity);
            generateManager.ShowBackground(map.Sprites);
            fitStage(map.GetContentBounds());
            AmbientParticles.Create(mapGroup.parent, mapGroup.GetSiblingIndex() + 1, stageData.themeId);
            AmbientCritters.Create(mapGroup.parent, mapGroup.GetSiblingIndex() + 2, stageData.themeId);
        }

        /// <summary>
        /// ステージを画面に合わせる（ゲームと同じ倍率。中心は StageOffset でずらす）
        /// </summary>
        /// <param name="_bounds"></param>
        private void fitStage(Rect _bounds)
        {
            float scale = MapViewController.GetFitScale(_bounds);
            mapGroup.localScale = new Vector3(scale, scale, 1f);
            mapGroup.anchoredPosition = StageOffset - _bounds.center * scale;
        }

        /// <summary>
        /// 冒険ボタン押下時の処理
        /// </summary>
        private void onClickAdventureButton()
        {
            startAdventureAsync().Forget();
        }

        /// <summary>
        /// 冒険を始める（全ステージクリア済みなら先にお知らせを出し、最後のステージを繰り返す）
        /// </summary>
        private async UniTaskVoid startAdventureAsync()
        {
            if (isPopupOpen)
            {
                return;
            }

            if (StageProgress.IsAllCleared())
            {
                if (await openPopupLockedAsync(ePopup.Alert, new AlertParam(MumuText.ALL_CLEAR_TITLE(), MumuText.ALL_CLEAR_BODY(), false)))
                {
                    return;
                }
            }

            GameSession.StartAdventure();
            GameSession.WalkFromIndex = -1;
            ViewManager.Instance.ToStageMap().Forget();
        }

        /// <summary>
        /// おさんぽボタン押下時の処理
        /// </summary>
        private void onClickStrollButton()
        {
            startStrollAsync().Forget();
        }

        /// <summary>
        /// 今日のおさんぽの残りのチャンスを、おさんぽボタンの下に出す
        /// </summary>
        private void showStrollChances()
        {
            TMPro.TMP_Text label = FloatText.CreateLabel(strollButton.transform, MumuText.STROLL_CHANCES(GameSession.DailyStrollRemaining, GameSession.DailyStrollCount), new Color(0.29f, 0.17f, 0.06f));
            if (label == null)
            {
                return;
            }
            var rect = (RectTransform)label.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = new Vector2(0f, -8f);
        }

        /// <summary>
        /// おさんぽを始める（今日のチャンスを使い切っていたら先に知らせる）
        /// </summary>
        private async UniTaskVoid startStrollAsync()
        {
            if (isPopupOpen)
            {
                return;
            }

            if (GameSession.DailyStrollRemaining == 0)
            {
                CommonUtility.PlaySe(eSe.AlertChime);
                if (await openPopupLockedAsync(ePopup.Alert, new AlertParam(MumuText.DAILY_DONE_TITLE(), MumuText.DAILY_DONE_BODY(), false)))
                {
                    return;
                }
            }

            GameSession.StartStroll();
            if (GameSession.IsDailyStroll)
            {
                CommonUtility.PlaySe(eSe.StrollStart);
            }
            ViewManager.Instance.ToGame().Forget();
        }

        /// <summary>
        /// おにわボタン押下時の処理
        /// </summary>
        private void onClickGardenButton()
        {
            if (isPopupOpen)
            {
                return;
            }
            ViewManager.Instance.ToGarden().Forget();
        }

        /// <summary>
        /// 設定ボタン押下時の処理
        /// </summary>
        private void onClickSettingsButton()
        {
            openSettingsAsync().Forget();
        }

        /// <summary>
        /// 設定ポップアップを開く
        /// </summary>
        private async UniTaskVoid openSettingsAsync()
        {
            if (isPopupOpen)
            {
                return;
            }
            await openPopupLockedAsync(ePopup.Settings, new SettingsParam(null, null));
        }

        /// <summary>
        /// ポップアップを開き、閉じるまで他の操作を止める（画面が破棄されたら true）
        /// </summary>
        /// <param name="_popup"></param>
        /// <param name="_param"></param>
        private async UniTask<bool> openPopupLockedAsync(ePopup _popup, BaseParam _param)
        {
            isPopupOpen = true;
            await PopupManager.Instance.Open(_popup, _param, destroyCancellationToken);
            isPopupOpen = false;
            return destroyCancellationToken.IsCancellationRequested;
        }
    }
}
