using HigLabo.DbSharp.MetaData;
using HigLabo.Core;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace DbSharpApplication;

public partial class UserDefinedTableTypeWindow : Window
{
    public UserDefinedTableTypeWindowViewModel ViewModel { get; set; }
    public GenerateSetting GenerateSetting
    {
        get { return this.ViewModel.GenerateSetting; }
    }
    public UserDefinedTableType UserDefinedTableType
    {
        get { return this.ViewModel.UserDefinedTableType; }
    }

    public UserDefinedTableTypeWindow(UserDefinedTableTypeWindowViewModel viewModel)
    {
        InitializeComponent();

        this.SetText();
        this.ViewModel = viewModel;
        this.DataContext = viewModel;

        ConfigData.Current.UserDefinedTableTypeWindow.Initialize(this);
        this.Closing += (sender, e) =>
        {
            if (ConfigData.Current.IsSaving) { e.Cancel = true; }
        };
        this.SetParameterProperty();
    }
    private void SetText()
    {
        this.OutputFolderPathLabel.Content = T.Text.OutputFolder;
        this.NamespaceNameLabel.Content = T.Text.Namespace;
        this.DatabaseKeyLabel.Content = T.Text.DatabaseKey;
        this.GenerateButton.Content = T.Text.Generate + "(_G)";
        this.CloseButton.Content = T.Text.Close + "(_C)";
    }
    private void SetParameterProperty()
    {
        var u = this.ViewModel.GenerateSetting.UserDefinedTableType.FirstOrDefault(el => el.Name == this.UserDefinedTableType.Name);
        if (u != null)
        {
            foreach (var item in u.Columns)
            {
                var c = this.UserDefinedTableType.Columns.Find(el => el.Name == item.Name);
                if (c != null)
                {
                    c.EnumName = item.EnumName;
                }
            }
        }
    }

    private async void GenerateButton_Click(object sender, RoutedEventArgs e)
    {
        var setting = this.ViewModel.GenerateSetting;
        var u = this.UserDefinedTableType;

        try
        {
            setting.GenerateSourceFile(u);
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message);
            return;
        }
        setting.UserDefinedTableType.RemoveAll(el => el.Name == u.Name);
        setting.UserDefinedTableType.Add(u);
        if (await ConfigData.Current.SaveAsync(this))
        {
            this.Close();
        }
    }
    private void CloseButton_Click(object sender, RoutedEventArgs e)
    {
        this.Close();
    }
}
