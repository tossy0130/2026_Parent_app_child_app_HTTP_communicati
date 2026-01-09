using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace _26_01_ParentWpf
{
    /// <summary>
    /// MainWindow.xaml の相互作用ロジック
    /// </summary>
    public partial class MainWindow : Window, INotifyPropertyChanged
    {

        // HTTPトークン
        private const string TOKEN_LIST = "ceis-shared-secret";
        private const string TOKEN_INSPECT = "ceis-shared-secret-inspect";


        public event PropertyChangedEventHandler PropertyChanged; // プロパティ変更イベント

        private readonly ApiClient _api;

        public ObservableCollection<PresetCheckItem> PresetItems { get; private set; } // プリセット一覧

        private string _selectedSummary; // 選択中のサマリー表示
        public string SelectedSummary
        {
            get { return _selectedSummary; }
            private set
            {
                if (_selectedSummary == value) return;

                _selectedSummary = value; // 値を設定
                OnChanged("SelectedSummary"); // プロパティ変更通知
                {

                }
            }
        }

        private string _imagePath; // 画像パス


        public MainWindow()
        {
            InitializeComponent();

            _api = new ApiClient(TOKEN_LIST, TOKEN_INSPECT); // APIクライアントを初期化

            PresetItems = new ObservableCollection<PresetCheckItem>(); // プリセット一覧を初期化
            CmbPresets.ItemsSource = PresetItems; // コンボボックスのアイテムソースを設定

            this.DataContext = this; // データコンテキストを設定

            TxtListUrl.Text = "http://127.0.0.1:18081/api/presets/list";
            TxtInspectUrl.Text = "http://127.0.0.1:18082/api/inspect/start";

            RebuildSelectedSummary(); // 選択中サマリーを再構築

        }


        private async void BtnUpdate_Click(object sender, RoutedEventArgs e)
        {

            try
            {
                Log("一覧取得開始...");

                var dto = await _api.FetchPresetListAsync(TxtListUrl.Text); // プリセット一覧を取得

                foreach (var it in PresetItems)
                {
                    it.PropertyChanged -= PresetItem_PropertyChanged; // イベントハンドラを解除

                }

                PresetItems.Clear(); // 既存のアイテムをクリア

                if (dto != null && dto.Presets != null)
                {
                    foreach (var p in dto.Presets)
                    {
                        if (p == null || string.IsNullOrEmpty(p.PresetName))
                        {
                            continue;
                        }

                        // 新しいPresetCheckItemを作成
                        var item = new PresetCheckItem
                        {
                            PresetName = p.PresetName,
                            IsChecked = false,
                            WasUsed = false
                        };

                        item.PropertyChanged += PresetItem_PropertyChanged; // プロパティ変更イベントを登録

                        PresetItems.Add(item); // アイテムを追加

                    }

                }

                Log("一覧取得OK: count=" + PresetItems.Count + " sentAt=" + (dto != null ? dto.SentAt : ""));
                RebuildSelectedSummary();

            }
            catch (Exception ex)
            {
                Log("一覧取得ERROR: " + ex.Message);
                MessageBox.Show(ex.ToString(), "ERROR");

            }

        }


        // 選択中サマリーを再構築

        private void PresetItem_PropertyChanged(object sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == "IsChecked")
            {
                RebuildSelectedSummary(); // 選択中サマリーを再構築
            }
        }

        private void BtnSelectImage_Click(object sender, RoutedEventArgs e)
        {
            var ofd = new OpenFileDialog();
            ofd.Filter = "Image|*.png;*.jpg;*.jpeg;*.bmp|All|*.*";
            if(ofd.ShowDialog() == true)
            {
                _imagePath = ofd.FileName;
                TxtImagePath.Text = _imagePath;
                Log("画像選択: " + _imagePath);
            }
        }

        private async void BtnStart_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // 検査開始
                var selectedNames = PresetItems.Where(it => it.IsChecked).Select(it => it.PresetName).ToList();

                if(selectedNames.Count == 0)
                {
                    MessageBox.Show("プリセットが選択されていません。", "警告");
                    return;
                }

                if (string.IsNullOrEmpty(_imagePath) || !File.Exists(_imagePath))
                {
                    MessageBox.Show("画像が選択されていません。", "警告");
                    return;
                }

                // 検査開始リクエストDTOを作成
                var requestTime = DateTime.Now.ToString("yyyyMMdd-HHmmss-fff");

                var bytes = File.ReadAllBytes(_imagePath); // 画像ファイルをバイト配列として読み込み
                var base64 = Convert.ToBase64String(bytes); // バイト配列をBase64エンコード

                var fmt = System.IO.Path.GetExtension(_imagePath).TrimStart('.').ToLowerInvariant(); // 画像フォーマットを取得
                if(fmt == "jpeg")
                {
                    fmt = "jpg";
                }

                var req = new InspectStartRequestDto
                {
                    RequestTime = requestTime,
                    PresetNames = selectedNames,
                    Image = new ImageDto
                    {
                        Format = fmt,
                        Base64 = base64
                    }
                };

                Log("検査開始POST: requestTime=" + requestTime + " presetCount=" + selectedNames.Count);

                var res = await _api.StartInspectAsync(TxtInspectUrl.Text, req);
                Log("検査レスポンス: status=" + res.Status + " requestTime=" + res.RequestTime);

                // 子から返ってきた座標を表示
                LvParentRegions.ItemsSource = res.Regions;

                Log("Regions returned: " + (res.Regions != null ? res.Regions.Count : 0));
                if (res.Regions != null)
                {
                    foreach (var r in res.Regions)
                        Log(string.Format("  {0}: ({1},{2}) {3}x{4}", r.PresetName, r.X, r.Y, r.W, r.H));
                }

                // 使用したプリセットを薄黄色にする（WasUsed）
                var used = new HashSet<string>(res.PresetNames ?? new List<string>());
                foreach(var item in PresetItems)
                {
                    item.WasUsed = used.Contains(item.PresetName);

                }


                if(res.Status != "OK")
                {
                    MessageBox.Show("子側 Error: " + res.Error, "Inspect");
                }


            }
            catch (Exception ex)
            {
                Log("検査開始ERROR: " + ex.Message);
                MessageBox.Show(ex.ToString(), "ERROR");
            }
        }

        private void PresetCheck_Click(object sender, RoutedEventArgs e)
        {
            // チェックしてもドロップダウンを閉じない
            CmbPresets.IsDropDownOpen = true;
            RebuildSelectedSummary();
        }

        private void RebuildSelectedSummary()
        {
            // 選択されたプリセットを取得
            var selected = PresetItems.Where(x => x.IsChecked).Select(x => x.PresetName).ToList();

            // selectedが 0だったら "(未選択)" を表示、そうでなければカンマ区切りで表示 
            SelectedSummary = (selected.Count == 0) ? "(未選択)" : string.Join(",", selected);

            // 選択数を表示
            TxtSelectedCount.Text = "選択数:" + selected.Count;

        }

        private void Log(string s)
        {
            TxtLog.AppendText("[" + DateTime.Now.ToString("HH:mm:ss") + "] " + s + Environment.NewLine);
            TxtLog.ScrollToEnd();
        }

        private void OnChanged(string name)
        {
            var h = PropertyChanged;
            if(h != null)
            {
                h(this, new PropertyChangedEventArgs(name)); // イベントを発火
            }
        }


    }
}
