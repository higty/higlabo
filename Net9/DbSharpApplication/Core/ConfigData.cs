using DbSharpApplication.Core;
using HigLabo.Core;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Xml.Serialization;

namespace DbSharpApplication;

public class ConfigData
{
    public class ConnectionStringSetting
    {
        public string Name { get; set; } = "";
        public string ConnectionString { get; set; } = "";
    }
    public static LanguageText<HigLaboText> Text { get; set; } = new();
    public static ConfigData Current = new ConfigData();
    public static readonly String DialogFilter = "XMLファイル (*.xml)|*.xml|すべてのファイル (*.*)|*.*";

    public static String SettingFolderPath = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile) + "\\HigLabo\\DbSharpApplication";
    public static String SettingFilePath
    {
        get { return SettingFolderPath + "\\ConfigData.xml"; }
    }

    public string SchemeFilePath { get; set; } = "";
    public List<string> SchemeFilePathList { get; init; } = new();
    public List<ConnectionStringSetting> ConnectionStringList { get; init; } = new();
    public WindowStateInfo MainWindow { get; set; } = new() {  Width = 1280 , Height = 900 };
    public WindowStateInfo StoredProcedureWindow { get; set; } = new();
    public WindowStateInfo UserDefinedTableTypeWindow { get; set; } = new();
    public WindowStateInfo DatabaseDefinitionWindow { get; set; } = new();

    public void EnsureFileExists()
    {
        var cv = new XmlConverter();
        Directory.CreateDirectory(SettingFolderPath);
        if (File.Exists(SettingFilePath) == false)
        {
            File.WriteAllText(SettingFilePath, cv.Serialize(this));
        }
        var defaultSchemeFilePath = Path.Combine(SettingFolderPath, "SchemeData.xml");
        if (File.Exists(defaultSchemeFilePath) == false)
        {
            File.WriteAllText(GetSchemeFilePath(), cv.Serialize(SchemeData.Current));
        }
    }

    [XmlIgnore]
    public bool IsSaving { get; private set; }

    public async Task<bool> SaveAsync(Window owner)
    {
        if (this.IsSaving) { return false; }

        this.IsSaving = true;
        var isEnabled = owner.IsEnabled;
        owner.IsEnabled = false;
        try
        {
            var cv = new XmlConverter();
            var settingFilePath = SettingFilePath;
            var settingXmlText = cv.Serialize(this);
            var schemeFilePath = this.GetSchemeFilePath();
            var schemeXmlText = cv.Serialize(SchemeData.Current);
            await WriteAllTextWithRetryAsync(settingFilePath, settingXmlText);
            await WriteAllTextWithRetryAsync(schemeFilePath, schemeXmlText);
            return true;
        }
        catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
        {
            MessageBox.Show(owner, T.Text.Get("Failed to save the file.", "ファイルの保存に失敗しました。")
                + Environment.NewLine + ex.Message,
                T.Text.Get("Save failed", "保存失敗"), MessageBoxButton.OK, MessageBoxImage.Error);
            return false;
        }
        finally
        {
            owner.IsEnabled = isEnabled;
            this.IsSaving = false;
        }
    }
    private static async Task WriteAllTextWithRetryAsync(string filePath, string text)
    {
        var retryCount = 0;
        while (true)
        {
            try
            {
                File.WriteAllText(filePath, text);
                return;
            }
            catch (IOException ex) when (retryCount < 3 && IsFileLockError(ex))
            {
                retryCount++;
                await Task.Delay(200);
            }
        }
    }
    private static bool IsFileLockError(IOException exception)
    {
        // Sharing violation, lock violation, or an open user-mapped section.
        return exception.HResult is unchecked((int)0x80070020)
            or unchecked((int)0x80070021)
            or unchecked((int)0x800704C8);
    }
    public static void Load()
    {
        if (File.Exists(SettingFilePath) == true)
        {
            var xmlText = File.ReadAllText(SettingFilePath);
            try
            {
                var cv = new XmlConverter();
                ConfigData.Current = cv.Deserialize<ConfigData>(xmlText)!;
            }
            catch
            {
                ConfigData.Current = new ConfigData();
            }
        }
        else
        {
            ConfigData.Current = new ConfigData();
        }

        if (ConfigData.Current.SchemeFilePathList.Count == 0)
        {
            ConfigData.Current.SchemeFilePath = Path.Combine(SettingFolderPath, "SchemeData.xml");
            ConfigData.Current.SchemeFilePathList.Add(ConfigData.Current.SchemeFilePath);
        }
        ConfigData.Current.LoadSchemeFile(ConfigData.Current.GetSchemeFilePath());
        var ff = ConfigData.Current.SchemeFilePathList.Distinct().ToList();
        ConfigData.Current.SchemeFilePathList.Clear();
        ConfigData.Current.SchemeFilePathList.AddRange(ff);
    }

    public string GetSchemeFilePath()
    {
        if (this.SchemeFilePath.IsNullOrEmpty())
        {
            return Path.Combine(SettingFolderPath, "SchemeData.xml");
        }
        return this.SchemeFilePath;
    }
    public void LoadSchemeFile(string filePath)
    {
        try
        {
            var xmlText = File.ReadAllText(filePath);
            var cv = new XmlConverter();
            SchemeData.Current = cv.Deserialize<SchemeData>(xmlText)!;
        }
        catch
        {
            MessageBox.Show("File not found." + Environment.NewLine + filePath);
        }
    }
}
