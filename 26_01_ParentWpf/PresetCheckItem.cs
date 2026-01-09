using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace _26_01_ParentWpf
{
    public sealed class PresetCheckItem : INotifyPropertyChanged
    {

        public event PropertyChangedEventHandler PropertyChanged; //プロパティ変更イベント

        public string PresetName { get; set; } // プリセット名
        
        private bool _isChecked; // チェック状態

        // チェック状態プロパティ
        public bool IsChecked
        {
            get { return _isChecked; }
            set
            {
                if (_isChecked == value) return;
                _isChecked = value;
                OnChanged("IsChecked");
            }
        }

        private bool _wasUsed;
        public bool WasUsed
        {
            get { return _wasUsed; }
            set
            {
                if(_wasUsed == value) return;
                _wasUsed = value;
                OnChanged("WasUsed");
            }
        }

        // プロパティ変更通知メソッド
        private void OnChanged(string name)
        {
            var h = PropertyChanged; // イベントハンドラを取得
            if (h != null)
            {
                h(this, new PropertyChangedEventArgs(name)); // イベントを発火
            }
        }


    }
}
