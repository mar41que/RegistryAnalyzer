using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace RegistryAnalyzer
{
    public partial class Form1 : Form
    {
        // Элементы управления
        private TreeView treeViewRegistry;
        private ListView listViewValues;
        private ColumnHeader columnHeaderName;
        private ColumnHeader columnHeaderType;
        private ColumnHeader columnHeaderValue;
        private StatusStrip statusStrip;
        private ToolStripStatusLabel toolStripStatusLabel;
        private MenuStrip menuStrip;
        private ToolStripMenuItem fileMenu;
        private ToolStripMenuItem loadHiveMenuItem;
        private ToolStripMenuItem unloadHiveMenuItem;
        private ToolStripMenuItem saveHiveMenuItem;
        private ToolStripMenuItem exitMenuItem;
        private ToolStripMenuItem analysisMenu;
        private ToolStripMenuItem usersMenuItem;
        private ToolStripMenuItem networkMenuItem;
        private ToolStripMenuItem osMenuItem;
        private ToolStripMenuItem hardwareMenuItem;
        private ToolStripMenuItem softwareMenuItem;
        private ToolStripMenuItem autorunMenuItem;

        // Хранилище для загруженных кустов (чтобы выгружать при закрытии)
        private List<string> loadedHives = new List<string>();

        public Form1()
        {
            InitializeComponent();
            LoadRootKeys();
        }

        private void InitializeComponent()
        {
            // Создание элементов
            this.treeViewRegistry = new TreeView();
            this.listViewValues = new ListView();
            this.columnHeaderName = new ColumnHeader();
            this.columnHeaderType = new ColumnHeader();
            this.columnHeaderValue = new ColumnHeader();
            this.statusStrip = new StatusStrip();
            this.toolStripStatusLabel = new ToolStripStatusLabel();
            this.menuStrip = new MenuStrip();
            this.fileMenu = new ToolStripMenuItem("Файл");
            this.loadHiveMenuItem = new ToolStripMenuItem("Загрузить куст...");
            this.unloadHiveMenuItem = new ToolStripMenuItem("Выгрузить куст");
            this.saveHiveMenuItem = new ToolStripMenuItem("Сохранить дамп куста...");
            this.exitMenuItem = new ToolStripMenuItem("Выход");
            this.analysisMenu = new ToolStripMenuItem("Анализ");
            this.usersMenuItem = new ToolStripMenuItem("Пользователи");
            this.networkMenuItem = new ToolStripMenuItem("Сетевой стек");
            this.osMenuItem = new ToolStripMenuItem("Операционная система");
            this.hardwareMenuItem = new ToolStripMenuItem("Оборудование");
            this.softwareMenuItem = new ToolStripMenuItem("Программное обеспечение");
            this.autorunMenuItem = new ToolStripMenuItem("Автозагрузка");

            // Настройка menuStrip
            this.fileMenu.DropDownItems.AddRange(new ToolStripItem[] {
                this.loadHiveMenuItem,
                this.unloadHiveMenuItem,
                this.saveHiveMenuItem,
                new ToolStripSeparator(),
                this.exitMenuItem
            });
            this.analysisMenu.DropDownItems.AddRange(new ToolStripItem[] {
                this.usersMenuItem,
                this.networkMenuItem,
                this.osMenuItem,
                this.hardwareMenuItem,
                this.softwareMenuItem,
                this.autorunMenuItem
            });
            this.menuStrip.Items.AddRange(new ToolStripItem[] {
                this.fileMenu,
                this.analysisMenu
            });

            // Настройка listViewValues
            this.listViewValues.Columns.AddRange(new ColumnHeader[] {
                this.columnHeaderName, this.columnHeaderType, this.columnHeaderValue});
            this.listViewValues.FullRowSelect = true;
            this.listViewValues.View = View.Details;
            this.columnHeaderName.Text = "Имя";
            this.columnHeaderType.Text = "Тип";
            this.columnHeaderValue.Text = "Значение";

            // Разделение формы
            this.treeViewRegistry.Dock = DockStyle.Left;
            this.treeViewRegistry.Width = 300;
            this.listViewValues.Dock = DockStyle.Fill;
            this.statusStrip.Items.Add(this.toolStripStatusLabel);
            this.statusStrip.Dock = DockStyle.Bottom;

            // События
            this.treeViewRegistry.BeforeExpand += treeViewRegistry_BeforeExpand;
            this.treeViewRegistry.AfterSelect += treeViewRegistry_AfterSelect;
            this.loadHiveMenuItem.Click += LoadHiveMenuItem_Click;
            this.unloadHiveMenuItem.Click += UnloadHiveMenuItem_Click;
            this.saveHiveMenuItem.Click += SaveHiveMenuItem_Click;
            this.exitMenuItem.Click += (s, e) => Application.Exit();
            this.usersMenuItem.Click += (s, e) => ShowAnalysis(GetUsers, "Пользователи");
            this.networkMenuItem.Click += (s, e) => ShowAnalysis(GetNetworkAdapters, "Сетевой стек");
            this.osMenuItem.Click += (s, e) => ShowAnalysis(GetOSInfo, "Операционная система");
            this.hardwareMenuItem.Click += (s, e) => ShowAnalysis(GetHardwareInfo, "Оборудование");
            this.softwareMenuItem.Click += (s, e) => ShowAnalysis(GetInstalledSoftware, "Программное обеспечение");
            this.autorunMenuItem.Click += (s, e) => ShowAnalysis(GetAutoRun, "Автозагрузка");

            // Добавление элементов на форму
            this.Controls.Add(this.listViewValues);
            this.Controls.Add(this.treeViewRegistry);
            this.Controls.Add(this.statusStrip);
            this.Controls.Add(this.menuStrip);
            this.MainMenuStrip = this.menuStrip;

            this.Text = "Анализатор реестра Windows";
            this.Size = new Size(900, 600);
        }

        // Загрузка корневых разделов
        private void LoadRootKeys()
        {
            treeViewRegistry.Nodes.Clear();
            AddRootNode("HKEY_CLASSES_ROOT", Registry.ClassesRoot);
            AddRootNode("HKEY_CURRENT_USER", Registry.CurrentUser);
            AddRootNode("HKEY_LOCAL_MACHINE", Registry.LocalMachine);
            AddRootNode("HKEY_USERS", Registry.Users);
            AddRootNode("HKEY_CURRENT_CONFIG", Registry.CurrentConfig);
        }

        private void AddRootNode(string name, RegistryKey rootKey)
        {
            TreeNode node = new TreeNode(name);
            try
            {
                node.Tag = rootKey;
                node.Nodes.Add("dummy");
            }
            catch (UnauthorizedAccessException)
            {
                node.ForeColor = Color.Gray;
                node.Tag = null;
                node.Nodes.Add("Нет доступа");
            }
            treeViewRegistry.Nodes.Add(node);
        }

        // Загрузка подразделов при раскрытии
        private void treeViewRegistry_BeforeExpand(object sender, TreeViewCancelEventArgs e)
        {
            if (e.Node.Nodes.Count == 1 && e.Node.Nodes[0].Text == "dummy")
            {
                e.Node.Nodes.Clear();
                RegistryKey key = (RegistryKey)e.Node.Tag;
                if (key != null)
                {
                    try
                    {
                        string[] subKeyNames = key.GetSubKeyNames();
                        foreach (string subName in subKeyNames)
                        {
                            TreeNode subNode = new TreeNode(subName);
                            try
                            {
                                RegistryKey subKey = key.OpenSubKey(subName);
                                subNode.Tag = subKey;
                                if (subKey != null && subKey.SubKeyCount > 0)
                                    subNode.Nodes.Add("dummy");
                            }
                            catch (UnauthorizedAccessException)
                            {
                                subNode.ForeColor = Color.Gray;
                                subNode.Tag = null;
                            }
                            e.Node.Nodes.Add(subNode);
                        }
                    }
                    catch (UnauthorizedAccessException)
                    {
                        TreeNode accessDeniedNode = new TreeNode("Нет доступа");
                        accessDeniedNode.ForeColor = Color.Gray;
                        e.Node.Nodes.Add(accessDeniedNode);
                    }
                    catch (Exception ex)
                    {
                        TreeNode errorNode = new TreeNode("Ошибка: " + ex.Message);
                        errorNode.ForeColor = Color.Red;
                        e.Node.Nodes.Add(errorNode);
                    }
                }
            }
        }

        // Отображение значений выбранного узла
        private void treeViewRegistry_AfterSelect(object sender, TreeViewEventArgs e)
        {
            listViewValues.Items.Clear();
            RegistryKey key = (RegistryKey)e.Node.Tag;
            if (key == null) return;

            toolStripStatusLabel.Text = key.Name;

            string[] valueNames = key.GetValueNames();
            foreach (string name in valueNames)
            {
                object value = key.GetValue(name);
                RegistryValueKind kind = key.GetValueKind(name);
                ListViewItem item = new ListViewItem(string.IsNullOrEmpty(name) ? "(Default)" : name);
                item.SubItems.Add(kind.ToString());
                item.SubItems.Add(value?.ToString() ?? "");
                listViewValues.Items.Add(item);
            }
        }

        // Загрузка куста реестра из файла
        private void LoadHiveMenuItem_Click(object sender, EventArgs e)
        {
            using (OpenFileDialog ofd = new OpenFileDialog())
            {
                ofd.Title = "Выберите файл куста реестра";
                ofd.Filter = "Файлы кустов (*.*)|*.*";
                if (ofd.ShowDialog() == DialogResult.OK)
                {
                    string mountPoint = Path.GetFileNameWithoutExtension(ofd.FileName);
                    // Очищаем от недопустимых символов
                    mountPoint = new string(mountPoint.Where(c => char.IsLetterOrDigit(c)).ToArray());
                    if (string.IsNullOrEmpty(mountPoint))
                        mountPoint = "TempHive";

                    try
                    {
                        if (RegistryHiveLoader.LoadHive(ofd.FileName, mountPoint))
                        {
                            loadedHives.Add(mountPoint);
                            // Обновляем дерево: добавляем новый узел в HKLM
                            TreeNode hklmNode = FindNodeByText(treeViewRegistry.Nodes, "HKEY_LOCAL_MACHINE");
                            if (hklmNode != null)
                            {
                                // Проверяем, не загружен ли уже такой узел
                                if (!hklmNode.Nodes.ContainsKey(mountPoint))
                                {
                                    TreeNode newHiveNode = new TreeNode(mountPoint);
                                    newHiveNode.Name = mountPoint;
                                    RegistryKey loadedKey = Registry.LocalMachine.OpenSubKey(mountPoint);
                                    newHiveNode.Tag = loadedKey;
                                    if (loadedKey != null && loadedKey.SubKeyCount > 0)
                                        newHiveNode.Nodes.Add("dummy");
                                    hklmNode.Nodes.Add(newHiveNode);
                                }
                            }
                            MessageBox.Show($"Куст успешно загружен в HKEY_LOCAL_MACHINE\\{mountPoint}", "Успех", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        }
                        else
                        {
                            MessageBox.Show("Не удалось загрузить куст. Возможно, файл повреждён или недостаточно прав.", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        }
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"Ошибка при загрузке куста: {ex.Message}", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }
        }

        // Выгрузка куста
        private void UnloadHiveMenuItem_Click(object sender, EventArgs e)
        {
            if (loadedHives.Count == 0)
            {
                MessageBox.Show("Нет загруженных кустов.", "Информация", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            string mountPoint = loadedHives.Last(); // выгружаем последний загруженный
            try
            {
                if (RegistryHiveLoader.UnloadHive(mountPoint))
                {
                    loadedHives.Remove(mountPoint);
                    // Удаляем узел из дерева
                    TreeNode hklmNode = FindNodeByText(treeViewRegistry.Nodes, "HKEY_LOCAL_MACHINE");
                    if (hklmNode != null)
                    {
                        TreeNode toRemove = hklmNode.Nodes[mountPoint];
                        if (toRemove != null)
                            hklmNode.Nodes.Remove(toRemove);
                    }
                    MessageBox.Show($"Куст {mountPoint} успешно выгружен.", "Успех", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                else
                {
                    MessageBox.Show("Не удалось выгрузить куст.", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при выгрузке куста: {ex.Message}", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // Сохранение дампа выбранного узла
        private void SaveHiveMenuItem_Click(object sender, EventArgs e)
        {
            if (treeViewRegistry.SelectedNode == null)
            {
                MessageBox.Show("Выберите раздел для сохранения.", "Информация", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            RegistryKey key = treeViewRegistry.SelectedNode.Tag as RegistryKey;
            if (key == null)
            {
                MessageBox.Show("Невозможно сохранить этот раздел (нет доступа или это временный узел).", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            string keyPath = key.Name;
            using (SaveFileDialog sfd = new SaveFileDialog())
            {
                sfd.Title = "Сохранить куст как...";
                sfd.Filter = "Файлы кустов (*.hiv)|*.hiv|Все файлы (*.*)|*.*";
                if (sfd.ShowDialog() == DialogResult.OK)
                {
                    try
                    {
                        SaveRegistryHive(keyPath, sfd.FileName);
                        MessageBox.Show($"Куст сохранён в {sfd.FileName}", "Успех", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"Ошибка при сохранении: {ex.Message}", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }
        }

        private void SaveRegistryHive(string keyPath, string outputFile)
        {
            Process process = new Process();
            process.StartInfo.FileName = "reg.exe";
            process.StartInfo.Arguments = $"save \"{keyPath}\" \"{outputFile}\"";
            process.StartInfo.UseShellExecute = false;
            process.StartInfo.CreateNoWindow = true;
            process.StartInfo.RedirectStandardOutput = true;
            process.StartInfo.RedirectStandardError = true;
            process.Start();
            process.WaitForExit();

            if (process.ExitCode != 0)
            {
                string error = process.StandardError.ReadToEnd();
                throw new Exception($"reg save завершился с ошибкой: {error}");
            }
        }

        // Вспомогательный метод для поиска узла по тексту
        private TreeNode FindNodeByText(TreeNodeCollection nodes, string text)
        {
            foreach (TreeNode node in nodes)
            {
                if (node.Text == text)
                    return node;
                TreeNode found = FindNodeByText(node.Nodes, text);
                if (found != null)
                    return found;
            }
            return null;
        }

        // Методы анализа
        private void ShowAnalysis<T>(Func<List<T>> dataGetter, string title)
        {
            try
            {
                var data = dataGetter();
                AnalysisForm<T> form = new AnalysisForm<T>(data, title);
                form.ShowDialog();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при получении данных: {ex.Message}", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ShowAnalysis(Func<object> dataGetter, string title)
        {
            try
            {
                var data = dataGetter();
                AnalysisForm<object> form = new AnalysisForm<object>(new List<object> { data }, title);
                form.ShowDialog();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при получении данных: {ex.Message}", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // --- Аналитические методы ---
        public List<UserInfo> GetUsers()
        {
            var users = new List<UserInfo>();
            using (var key = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion\ProfileList"))
            {
                if (key != null)
                {
                    foreach (string sid in key.GetSubKeyNames())
                    {
                        using (var profileKey = key.OpenSubKey(sid))
                        {
                            if (profileKey != null)
                            {
                                string profilePath = profileKey.GetValue("ProfileImagePath")?.ToString();
                                users.Add(new UserInfo { SID = sid, ProfilePath = profilePath });
                            }
                        }
                    }
                }
            }
            return users;
        }

        public List<NetworkAdapter> GetNetworkAdapters()
        {
            var adapters = new List<NetworkAdapter>();
            using (var key = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Services\Tcpip\Parameters\Interfaces"))
            {
                if (key != null)
                {
                    foreach (string guid in key.GetSubKeyNames())
                    {
                        using (var ifKey = key.OpenSubKey(guid))
                        {
                            if (ifKey != null)
                            {
                                var adapter = new NetworkAdapter
                                {
                                    Guid = guid,
                                    IPAddress = ifKey.GetValue("DhcpIPAddress")?.ToString() ?? ifKey.GetValue("IPAddress")?.ToString(),
                                    SubnetMask = ifKey.GetValue("DhcpSubnetMask")?.ToString() ?? ifKey.GetValue("SubnetMask")?.ToString(),
                                    DHCPEnabled = ifKey.GetValue("DhcpEnabled")?.ToString() == "1"
                                };
                                adapters.Add(adapter);
                            }
                        }
                    }
                }
            }
            return adapters;
        }

        public OSInfo GetOSInfo()
        {
            using (var key = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion"))
            {
                if (key != null)
                {
                    return new OSInfo
                    {
                        ProductName = key.GetValue("ProductName")?.ToString(),
                        CurrentVersion = key.GetValue("CurrentVersion")?.ToString(),
                        CurrentBuild = key.GetValue("CurrentBuild")?.ToString(),
                        RegisteredOwner = key.GetValue("RegisteredOwner")?.ToString(),
                        InstallationId = key.GetValue("InstallationId")?.ToString()
                    };
                }
            }
            return null;
        }

        public HardwareInfo GetHardwareInfo()
        {
            var info = new HardwareInfo();
            using (var key = Registry.LocalMachine.OpenSubKey(@"HARDWARE\DESCRIPTION\System\CentralProcessor\0"))
            {
                info.Processor = key?.GetValue("ProcessorNameString")?.ToString() ?? "Неизвестно";
            }
            using (var key = Registry.LocalMachine.OpenSubKey(@"HARDWARE\DESCRIPTION\System\BIOS"))
            {
                info.BIOSVendor = key?.GetValue("BIOSVendor")?.ToString();
                info.BIOSVersion = key?.GetValue("BIOSVersion")?.ToString();
                info.BIOSReleaseDate = key?.GetValue("BIOSReleaseDate")?.ToString();
            }
            using (var key = Registry.LocalMachine.OpenSubKey(@"HARDWARE\DESCRIPTION\System"))
            {
                info.SystemManufacturer = key?.GetValue("SystemManufacturer")?.ToString();
                info.SystemProductName = key?.GetValue("SystemProductName")?.ToString();
            }
            using (var key = Registry.LocalMachine.OpenSubKey(@"HARDWARE\DEVICEMAP\Video"))
            {
                if (key != null)
                {
                    foreach (string valueName in key.GetValueNames())
                    {
                        object val = key.GetValue(valueName);
                        if (val != null)
                        {
                            info.VideoAdapter = val.ToString();
                            break;
                        }
                    }
                }
            }
            return info;
        }

        public List<InstalledSoftware> GetInstalledSoftware()
        {
            var software = new List<InstalledSoftware>();
            string[] uninstallKeys = new[]
            {
                @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall",
                @"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall"
            };

            // Перебираем корни реестра: LocalMachine и CurrentUser
            RegistryKey[] roots = new RegistryKey[] { Registry.LocalMachine, Registry.CurrentUser };
            foreach (var root in roots)
            {
                foreach (string uninstallPath in uninstallKeys)
                {
                    using (var key = root.OpenSubKey(uninstallPath))
                    {
                        if (key != null)
                        {
                            foreach (string subKeyName in key.GetSubKeyNames())
                            {
                                using (var appKey = key.OpenSubKey(subKeyName))
                                {
                                    if (appKey != null)
                                    {
                                        string displayName = appKey.GetValue("DisplayName")?.ToString();
                                        if (!string.IsNullOrEmpty(displayName))
                                        {
                                            software.Add(new InstalledSoftware
                                            {
                                                Name = displayName,
                                                Version = appKey.GetValue("DisplayVersion")?.ToString(),
                                                Publisher = appKey.GetValue("Publisher")?.ToString(),
                                                InstallDate = appKey.GetValue("InstallDate")?.ToString()
                                            });
                                        }
                                    }
                                }
                            }
                        }
                    }
                }
            }
            return software;
        }

        public List<AutoRunEntry> GetAutoRun()
        {
            var autoruns = new List<AutoRunEntry>();
            string[] runPaths = new[]
            {
                @"SOFTWARE\Microsoft\Windows\CurrentVersion\Run",
                @"SOFTWARE\Microsoft\Windows\CurrentVersion\RunOnce"
            };

            RegistryKey[] roots = new RegistryKey[] { Registry.LocalMachine, Registry.CurrentUser };
            foreach (var root in roots)
            {
                foreach (string runPath in runPaths)
                {
                    using (var key = root.OpenSubKey(runPath))
                    {
                        if (key != null)
                        {
                            foreach (string valueName in key.GetValueNames())
                            {
                                autoruns.Add(new AutoRunEntry
                                {
                                    Name = valueName,
                                    Command = key.GetValue(valueName)?.ToString(),
                                    Location = root.Name + "\\" + runPath
                                });
                            }
                        }
                    }
                }
            }
            return autoruns;
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            // Выгружаем все загруженные кусты при закрытии
            foreach (string hive in loadedHives.ToList())
            {
                try
                {
                    RegistryHiveLoader.UnloadHive(hive);
                }
                catch { }
            }
            base.OnFormClosed(e);
        }
    }

    // --- Вспомогательный класс для загрузки кустов через WinAPI ---
    public static class RegistryHiveLoader
    {
        [DllImport("advapi32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern int RegLoadKey(uint hKey, string lpSubKey, string lpFile);

        [DllImport("advapi32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern int RegUnLoadKey(uint hKey, string lpSubKey);

        private const uint HKEY_LOCAL_MACHINE = 0x80000002;

        public static bool LoadHive(string filePath, string mountPoint)
        {
            int result = RegLoadKey(HKEY_LOCAL_MACHINE, mountPoint, filePath);
            return result == 0; // ERROR_SUCCESS
        }

        public static bool UnloadHive(string mountPoint)
        {
            int result = RegUnLoadKey(HKEY_LOCAL_MACHINE, mountPoint);
            return result == 0;
        }
    }

    // --- Модели данных для анализа ---
    public class UserInfo
    {
        public string SID { get; set; }
        public string ProfilePath { get; set; }

        public override string ToString() => $"{SID} - {ProfilePath}";
    }

    public class NetworkAdapter
    {
        public string Guid { get; set; }
        public string IPAddress { get; set; }
        public string SubnetMask { get; set; }
        public bool DHCPEnabled { get; set; }

        public override string ToString() => $"{Guid} : {IPAddress}";
    }

    public class OSInfo
    {
        public string ProductName { get; set; }
        public string CurrentVersion { get; set; }
        public string CurrentBuild { get; set; }
        public string RegisteredOwner { get; set; }
        public string InstallationId { get; set; }

        public override string ToString() => ProductName;
    }

    public class HardwareInfo
    {
        public string Processor { get; set; }
        public string BIOSVendor { get; set; }
        public string BIOSVersion { get; set; }
        public string BIOSReleaseDate { get; set; }
        public string SystemManufacturer { get; set; }
        public string SystemProductName { get; set; }
        public string VideoAdapter { get; set; }

        public override string ToString() => Processor;
    }

    public class InstalledSoftware
    {
        public string Name { get; set; }
        public string Version { get; set; }
        public string Publisher { get; set; }
        public string InstallDate { get; set; }

        public override string ToString() => Name;
    }

    public class AutoRunEntry
    {
        public string Name { get; set; }
        public string Command { get; set; }
        public string Location { get; set; }

        public override string ToString() => Name;
    }

    // --- Общая форма для отображения анализа ---
    public partial class AnalysisForm<T> : Form
    {
        private DataGridView dataGridView;

        public AnalysisForm(List<T> data, string title)
        {
            this.Text = title;
            this.Size = new Size(800, 500);
            InitializeComponent();
            dataGridView.DataSource = data;
        }

        private void InitializeComponent()
        {
            dataGridView = new DataGridView();
            dataGridView.Dock = DockStyle.Fill;
            dataGridView.ReadOnly = true;
            dataGridView.AllowUserToAddRows = false;
            dataGridView.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.AllCells;
            this.Controls.Add(dataGridView);
        }
    }
}