#if UNITY_EDITOR
using System.Collections.Generic;

namespace mumu
{
    /// <summary>
    /// デバッグメニューの項目のまとまり（題名と、その中の項目）
    /// </summary>
    public class DebugGroup
    {
        /// <summary>まとまりの題名</summary>
        public string Title { get; }
        /// <summary>まとまりの中の項目（登録した順）</summary>
        public List<DebugItem> Items { get; } = new List<DebugItem>();

        /// <summary>
        /// 題名を持つ
        /// </summary>
        /// <param name="_title"></param>
        public DebugGroup(string _title)
        {
            Title = _title;
        }
    }
}
#endif
