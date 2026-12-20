using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Xml.Linq;

namespace UiTemplate
{
    // 单条通知：标题、正文、时间与已读状态。
    public sealed class NotificationItem : INotifyPropertyChanged
    {
        private bool isRead;

        public string Title { get; }
        public string Message { get; }
        public DateTime Time { get; }
        public bool IsRead
        {
            get { return isRead; }
            set { isRead = value; Changed(nameof(IsRead)); }
        }

        public NotificationItem(string title, string message)
            : this(title, message, DateTime.Now, false)
        {
        }

        public NotificationItem(string title, string message, DateTime time, bool isRead)
        {
            Title = title;
            Message = message;
            Time = time;
            this.isRead = isRead;
        }

        public event PropertyChangedEventHandler PropertyChanged;
        private void Changed(string name) { PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name)); }
    }

    // 全局通知状态：未读计数、面板开合、手动收起后的自动展开抑制。
    // 通知记录跨会话持久化到数据目录的 notifications.xml，重启后还原列表与已读状态。
    public sealed class NotificationCenter : INotifyPropertyChanged
    {
        private int unread;
        private bool panelOpen;
        // 用户手动收起后，后续保存只累加未读数，不再自动展开面板，直到手动点开。
        private bool suppressAutoOpen;
        private readonly string persistPath;
        private const int MaxItems = 50;

        public ObservableCollection<NotificationItem> Items { get; } = new ObservableCollection<NotificationItem>();

        public int UnreadCount
        {
            get { return unread; }
            private set { unread = value; Changed(nameof(UnreadCount)); Changed(nameof(HasUnread)); }
        }
        public bool HasUnread { get { return unread > 0; } }
        public bool PanelOpen
        {
            get { return panelOpen; }
            private set { panelOpen = value; Changed(nameof(PanelOpen)); }
        }

        public NotificationCenter() { }

        public NotificationCenter(string persistPath)
        {
            this.persistPath = persistPath;
            Load();
        }

        public void Add(string title, string message)
        {
            Items.Insert(0, new NotificationItem(title, message));
            UnreadCount++;
            if (!suppressAutoOpen) PanelOpen = true;
            Trim(); Save();
        }

        public void OpenPanel()
        {
            suppressAutoOpen = false;
            PanelOpen = true;
        }

        public void ClosePanel()
        {
            suppressAutoOpen = true;
            PanelOpen = false;
        }

        public void TogglePanel()
        {
            if (PanelOpen) ClosePanel();
            else OpenPanel();
        }

        public void MarkAllRead()
        {
            foreach (var item in Items) item.IsRead = true;
            UnreadCount = 0;
            Save();
        }

        public void Clear()
        {
            Items.Clear();
            UnreadCount = 0;
            Save();
        }

        private void Trim()
        {
            while (Items.Count > MaxItems) Items.RemoveAt(Items.Count - 1);
        }

        private void RecountUnread()
        {
            UnreadCount = Items.Count(i => !i.IsRead);
        }

        private void Load()
        {
            if (string.IsNullOrEmpty(persistPath) || !File.Exists(persistPath)) return;
            try
            {
                XElement root = XElement.Load(persistPath);
                foreach (var el in root.Elements("Item"))
                {
                    string title = (string)el.Attribute("Title") ?? "";
                    string message = (string)el.Attribute("Message") ?? "";
                    DateTime time;
                    if (!DateTime.TryParse((string)el.Attribute("Time"), out time)) time = DateTime.Now;
                    bool isRead = (string)el.Attribute("IsRead") == "true";
                    Items.Add(new NotificationItem(title, message, time, isRead));
                }
                RecountUnread();
            }
            catch { /* 持久化损坏时按空通知列表启动，不影响主流程。 */ }
        }

        private void Save()
        {
            if (string.IsNullOrEmpty(persistPath)) return;
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(persistPath));
                XElement root = new XElement("Notifications");
                foreach (var item in Items)
                {
                    root.Add(new XElement("Item",
                        new XAttribute("Title", item.Title),
                        new XAttribute("Message", item.Message),
                        new XAttribute("Time", item.Time.ToString("o")),
                        new XAttribute("IsRead", item.IsRead ? "true" : "false")));
                }
                string temporary = persistPath + "." + Guid.NewGuid().ToString("N") + ".tmp";
                root.Save(temporary);
                if (File.Exists(persistPath)) File.Replace(temporary, persistPath, null);
                else File.Move(temporary, persistPath);
                if (File.Exists(temporary)) File.Delete(temporary);
            }
            catch { /* 保存失败不打断通知展示。 */ }
        }

        public event PropertyChangedEventHandler PropertyChanged;
        private void Changed(string name) { PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name)); }
    }
}
