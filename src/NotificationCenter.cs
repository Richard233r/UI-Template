using System;
using System.Collections.Generic;
using System.Linq;

namespace UiTemplate
{
    // 单条通知：标题、副标题、时间与未读状态。纯模板演示数据，不绑定任何业务文件。
    public sealed class NotificationItem
    {
        public int Id { get; set; }
        public string Title { get; set; }
        public string Detail { get; set; }
        public string Time { get; set; }
        public bool IsRead { get; set; }
    }

    // 通知状态中心：维护未读数、条目列表。
    // 命令式刷新：界面订阅 Changed 事件后重建条目卡片，不引入 MVVM 绑定。
    public sealed class NotificationCenter
    {
        private readonly List<NotificationItem> items = new();
        private int nextId;

        public IReadOnlyList<NotificationItem> Items => items;
        public event Action Changed;

        public int UnreadCount => items.Count(i => !i.IsRead);
        public NotificationItem Add(string title, string detail)
        {
            var item = new NotificationItem { Id = ++nextId, Title = title, Detail = detail, Time = DateTime.Now.ToString("HH:mm") };
            items.Insert(0,item);
            Changed?.Invoke();
            return item;
        }
        public NotificationItem Add(string title) => Add(title, "");
        public void MarkAllRead()
        {
            foreach (var item in items) item.IsRead = true;
            Changed?.Invoke();
        }
    }
}
