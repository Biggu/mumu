namespace mumu
{
    /// <summary>
    /// ユーザー設定（SaveDataManager に保存）
    /// </summary>
    public static class GameSettings
    {
        /// <summary>効果音を鳴らすか</summary>
        public static bool IsSeEnabled
        {
            get => SaveDataManager.Data.isSeEnabled;
            set
            {
                SaveDataManager.Data.isSeEnabled = value;
                SaveDataManager.Save();
            }
        }

        /// <summary>巻き戻しを許可しているか（ゲーム画面の巻き戻しボタン）</summary>
        public static bool IsRewindAllowed
        {
            get => SaveDataManager.Data.isRewindAllowed;
            set
            {
                SaveDataManager.Data.isRewindAllowed = value;
                SaveDataManager.Save();
            }
        }

        /// <summary>BGM を鳴らすか</summary>
        public static bool IsBgmEnabled
        {
            get => SaveDataManager.Data.isBgmEnabled;
            set
            {
                SaveDataManager.Data.isBgmEnabled = value;
                SaveDataManager.Save();
            }
        }
    }
}