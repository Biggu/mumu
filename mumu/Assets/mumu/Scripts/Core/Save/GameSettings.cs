namespace mumu
{
    /// <summary>操作の種類</summary>
    public enum eControlMode
    {
        /// <summary>長押しで進む・戻す（ドラッグは経路を進める）</summary>
        LongPress = 0,
        /// <summary>ドラッグで進む（長押しは戻す時だけ）</summary>
        Drag = 1,
    }

    /// <summary>
    /// ユーザー設定（SaveDataManager に保存）
    /// </summary>
    public static class GameSettings
    {
        /// <summary>操作の種類（長押し／ドラッグ）</summary>
        public static eControlMode ControlMode
        {
            get => (eControlMode)SaveDataManager.Data.controlMode;
            set
            {
                SaveDataManager.Data.controlMode = (int)value;
                SaveDataManager.Save();
            }
        }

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