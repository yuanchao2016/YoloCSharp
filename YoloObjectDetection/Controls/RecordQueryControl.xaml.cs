using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using Microsoft.Win32;
using YoloObjectDetection.Data;
using YoloObjectDetection.Helpers;

namespace YoloObjectDetection.Controls
{
    public partial class RecordQueryControl : UserControl
    {
        private ObservableCollection<Record> _items = new ObservableCollection<Record>();
        private string _dbPath;

        public RecordQueryControl()
        {
            InitializeComponent();
            dgRecords.ItemsSource = _items;
            dpEnd.SelectedDate = DateTime.Now;
            dpStart.SelectedDate = DateTime.Now.AddDays(-7);
        }

        private void BtnOpenDb_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFileDialog();
            dlg.Filter = "SQLite DB|*.db;*.sqlite;*.sqlite3|All files|*.*";
            if (dlg.ShowDialog() == true)
            {
                _dbPath = dlg.FileName;
                txtDbPath.Text = _dbPath;
            }
        }

        private void BtnSearch_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrEmpty(_dbPath) || !File.Exists(_dbPath))
            {
                MessageBox.Show("请先选择有效的SQLite数据库文件。", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var name = txtName.Text?.Trim();
            var start = dpStart.SelectedDate ?? DateTime.MinValue;
            var end = (dpEnd.SelectedDate ?? DateTime.MaxValue).AddDays(1).AddTicks(-1);

            try
            {
                var results = SqliteHelper.QueryRecords(_dbPath, name, start, end);
                _items.Clear();
                foreach (var r in results)
                {
                    _items.Add(r);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("查询失败: " + ex.Message, "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void DgRecords_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (dgRecords.SelectedItem is Record r)
            {
                if (!string.IsNullOrEmpty(r.ImagePath) && File.Exists(r.ImagePath))
                {
                    try
                    {
                        var bmp = new BitmapImage();
                        bmp.BeginInit();
                        bmp.CacheOption = BitmapCacheOption.OnLoad;
                        bmp.UriSource = new Uri(r.ImagePath);
                        bmp.EndInit();
                        imgPreview.Source = bmp;
                    }
                    catch
                    {
                        imgPreview.Source = null;
                    }
                }
                else
                {
                    imgPreview.Source = null;
                }
            }
            else
            {
                imgPreview.Source = null;
            }
        }
    }
}
