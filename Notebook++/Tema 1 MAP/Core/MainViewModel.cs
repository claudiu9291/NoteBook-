using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using Microsoft.Win32;

namespace Tema_1_MAP 
{
    public class MainViewModel : ObservableObject
    {
        public ObservableCollection<FileViewModel> OpenFiles { get; set; }
        
        private FileViewModel _selectedFile;
        public FileViewModel SelectedFile
        {
            get => _selectedFile;
            set { _selectedFile = value; OnPropertyChanged(); }
        }

        private int _newFileCounter = 1;

        public ObservableCollection<DirectoryItemViewModel> Drives { get; set; }

        private bool _searchAllTabs;
        public bool SearchAllTabs
        {
            get => _searchAllTabs;
            set 
            { 
                _searchAllTabs = value; 
                OnPropertyChanged(); 
                OnPropertyChanged(nameof(SearchScopeText)); 
            }
        }
        public string SearchScopeText => SearchAllTabs ? "Search scope: All tabs" : "Search scope: Selected tab";
        private string _searchText;
        public string SearchText
        {
            get => _searchText;
            set { _searchText = value; _currentSearchIndex = 0; OnPropertyChanged(); }
        }

        private string _replaceText;
        public event Action<int, int> RequestHighlight; 
        private int _currentSearchIndex = 0; 

        public string ReplaceText
        {
            get => _replaceText;
            set { _replaceText = value; OnPropertyChanged(); }
        }

        private Visibility _explorerVisibility = Visibility.Visible;
        public Visibility ExplorerVisibility
        {
            get => _explorerVisibility;
            set { _explorerVisibility = value; OnPropertyChanged(); }
        }

        private string _copiedFolder = null; 
        public ICommand NewFileCommand { get; set; }
        public ICommand FindNextCommand { get; set; }
        public ICommand FindPreviousCommand { get; set; }
        public ICommand OpenFileCommand { get; set; }
        public ICommand SaveFileCommand { get; set; }
        public ICommand SaveFileAsCommand { get; set; }
        public ICommand CloseFileCommand { get; set; }
        public ICommand CloseAllFilesCommand { get; set; }
        
        public ICommand AboutCommand { get; set; }
        public ICommand ShowFindReplaceCommand { get; set; }
        public ICommand ToggleSearchScopeCommand { get; set; }

        public ICommand FindCommand { get; set; }
        public ICommand ReplaceCommand { get; set; }
        public ICommand ReplaceAllCommand { get; set; }
        public ICommand ShowStandardViewCommand { get; set; }
        public ICommand ShowFolderExplorerCommand { get; set; }
        public ICommand ExitCommand { get; set; }
        public ICommand OpenTreeFileCommand { get; set; }
        public ICommand TreeNewFileCommand { get; set; }
        public ICommand TreeCopyPathCommand { get; set; }
        public ICommand TreeCopyFolderCommand { get; set; }
        public ICommand TreePasteFolderCommand { get; set; }

        public MainViewModel()
        {
            OpenFiles = new ObservableCollection<FileViewModel>();
            Drives = new ObservableCollection<DirectoryItemViewModel>();

            foreach (var drive in DriveInfo.GetDrives().Where(d => d.IsReady))
            {
                Drives.Add(new DirectoryItemViewModel(drive.RootDirectory.FullName, NodeType.Drive));
            }

            NewFileCommand = new RelayCommand(o => AddNewFile());
            OpenFileCommand = new RelayCommand(o => OpenFile());
            SaveFileCommand = new RelayCommand(o => SaveFile(), o => SelectedFile != null);
            SaveFileAsCommand = new RelayCommand(o => SaveFileAs(), o => SelectedFile != null);
            CloseFileCommand = new RelayCommand(o => CloseFile(o as FileViewModel));
            CloseAllFilesCommand = new RelayCommand(o => CloseAllFiles(), o => OpenFiles.Count > 0);

            AboutCommand = new RelayCommand(o => ShowAboutWindow());
            ShowFindReplaceCommand = new RelayCommand(o => ShowFindReplaceWindow());
            ToggleSearchScopeCommand = new RelayCommand(o => SearchAllTabs = !SearchAllTabs);
            FindNextCommand = new RelayCommand(o => ExecuteFindNext());
            FindPreviousCommand = new RelayCommand(o => ExecuteFindPrevious());

            FindCommand = new RelayCommand(o => ExecuteFind());
            ReplaceCommand = new RelayCommand(o => ExecuteReplace());
            ReplaceAllCommand = new RelayCommand(o => ExecuteReplaceAll());
            ShowStandardViewCommand = new RelayCommand(o => ExplorerVisibility = Visibility.Collapsed);
            ShowFolderExplorerCommand = new RelayCommand(o => ExplorerVisibility = Visibility.Visible);

            ExitCommand = new RelayCommand(o => {
                CloseAllFiles(); 
                if (OpenFiles.Count == 0) Application.Current.Shutdown();
            });

            OpenTreeFileCommand = new RelayCommand(o => {
                if (o is DirectoryItemViewModel item && item.Type == NodeType.File)
                {
                    try
                    {
                        string text = File.ReadAllText(item.FullPath);
                        var newFile = new FileViewModel { Title = Path.GetFileName(item.FullPath), Content = text, FilePath = item.FullPath, IsDirty = false };
                        OpenFiles.Add(newFile);
                        SelectedFile = newFile;
                    }
                    catch (Exception ex) { MessageBox.Show("Eroare la citire: " + ex.Message); }
                }
            });
            TreeNewFileCommand = new RelayCommand(o => {
                if (o is DirectoryItemViewModel dir && dir.Type != NodeType.File)
                {
                    string newFilePath = Path.Combine(dir.FullPath, "NewFile.txt");
                    int count = 1;
                    while (File.Exists(newFilePath))
                    {
                        newFilePath = Path.Combine(dir.FullPath, $"NewFile ({count}).txt");
                        count++;
                    }
                    File.Create(newFilePath).Close();
                    dir.IsExpanded = false; dir.IsExpanded = true;
                }
            });

            TreeCopyPathCommand = new RelayCommand(o => {
                if (o is DirectoryItemViewModel dir) Clipboard.SetText(dir.FullPath);
            });

            TreeCopyFolderCommand = new RelayCommand(o => {
                if (o is DirectoryItemViewModel dir && dir.Type != NodeType.File) _copiedFolder = dir.FullPath;
            });

            TreePasteFolderCommand = new RelayCommand(o => {
                if (o is DirectoryItemViewModel dir && dir.Type != NodeType.File && !string.IsNullOrEmpty(_copiedFolder))
                {
                    try
                    {
                        CopyDirectoryInfo(new DirectoryInfo(_copiedFolder), new DirectoryInfo(Path.Combine(dir.FullPath, new DirectoryInfo(_copiedFolder).Name)));
                        dir.IsExpanded = false; dir.IsExpanded = true; 
                    }
                    catch (Exception ex) { MessageBox.Show("Eroare lipire: " + ex.Message); }
                }
            }, o => !string.IsNullOrEmpty(_copiedFolder));
            AddNewFile();
        }
        private void ExecuteFindNext()
        {
            if (string.IsNullOrEmpty(SearchText) || SelectedFile == null || string.IsNullOrEmpty(SelectedFile.Content)) return;

            string content = SelectedFile.Content;
            int index = content.IndexOf(SearchText, _currentSearchIndex, StringComparison.OrdinalIgnoreCase);

            if (index == -1 && _currentSearchIndex > 0)
            {
                index = content.IndexOf(SearchText, 0, StringComparison.OrdinalIgnoreCase);
            }

            if (index >= 0)
            {
                _currentSearchIndex = index + SearchText.Length;
                RequestHighlight?.Invoke(index, SearchText.Length); 
            }
            else
            {
                MessageBox.Show("Textul nu a fost găsit.", "Find");
            }
        }

        private void ExecuteFindPrevious()
        {
            if (string.IsNullOrEmpty(SearchText) || SelectedFile == null || string.IsNullOrEmpty(SelectedFile.Content)) return;

            string content = SelectedFile.Content;
            int startIndex = _currentSearchIndex - SearchText.Length - 1;
            if (startIndex < 0) startIndex = content.Length - 1;

            int index = content.LastIndexOf(SearchText, startIndex, StringComparison.OrdinalIgnoreCase);

            if (index == -1 && startIndex < content.Length - 1)
            {
                index = content.LastIndexOf(SearchText, content.Length - 1, StringComparison.OrdinalIgnoreCase);
            }

            if (index >= 0)
            {
                _currentSearchIndex = index + SearchText.Length;
                RequestHighlight?.Invoke(index, SearchText.Length);
            }
            else
            {
                MessageBox.Show("Textul nu a fost găsit.", "Find");
            }
        }
        public void AddNewFile()
        {
            var newFile = new FileViewModel();
            newFile.Title = "New File " + _newFileCounter.ToString();
            newFile.Content = "";
            newFile.IsDirty = false;
            
            _newFileCounter++;
            
            OpenFiles.Add(newFile);
            SelectedFile = newFile;
        }

        private void OpenFile()
        {
            OpenFileDialog openFileDialog = new OpenFileDialog();
            openFileDialog.Filter = "Text documents (*.txt)|*.txt|All files (*.*)|*.*";
            
            if (openFileDialog.ShowDialog() == true)
            {
                string text = File.ReadAllText(openFileDialog.FileName);
                
                var newFile = new FileViewModel();
                newFile.Title = Path.GetFileName(openFileDialog.FileName);
                newFile.Content = text;
                newFile.FilePath = openFileDialog.FileName;
                newFile.IsDirty = false;
                
                OpenFiles.Add(newFile);
                SelectedFile = newFile; 
            }
        }

        private void CopyDirectoryInfo(DirectoryInfo source, DirectoryInfo target)
        {
            Directory.CreateDirectory(target.FullName);
            foreach (FileInfo fi in source.GetFiles())
            {
                fi.CopyTo(Path.Combine(target.FullName, fi.Name), true);
            }
            foreach (DirectoryInfo diSourceSubDir in source.GetDirectories())
            {
                DirectoryInfo nextTargetSubDir = target.CreateSubdirectory(diSourceSubDir.Name);
                CopyDirectoryInfo(diSourceSubDir, nextTargetSubDir);
            }
        }
        private void SaveFile()
        {
            if (SelectedFile == null) return;

            if (string.IsNullOrEmpty(SelectedFile.FilePath))
            {
                SaveFileAs();
            }
            else
            {
                File.WriteAllText(SelectedFile.FilePath, SelectedFile.Content);
                SelectedFile.IsDirty = false;
            }
        }

        private void SaveFileAs()
        {
            if (SelectedFile == null) return;

            SaveFileDialog saveFileDialog = new SaveFileDialog();
            saveFileDialog.Filter = "Text documents (*.txt)|*.txt|All files (*.*)|*.*";
            saveFileDialog.FileName = SelectedFile.Title.Replace(" *", ""); 

            if (saveFileDialog.ShowDialog() == true)
            {
                File.WriteAllText(saveFileDialog.FileName, SelectedFile.Content);
                SelectedFile.FilePath = saveFileDialog.FileName;
                SelectedFile.Title = Path.GetFileName(saveFileDialog.FileName);
                SelectedFile.IsDirty = false;
            }
        }

        private void CloseFile(FileViewModel fileToClose)
        {
            if (fileToClose == null) return;

            if (fileToClose.IsDirty)
            {
                var result = MessageBox.Show(
                    $"Fișierul '{fileToClose.Title}' are modificări nesalvate. Doriți să îl salvați înainte de închidere?", 
                    "Salvare fișier", 
                    MessageBoxButton.YesNoCancel, 
                    MessageBoxImage.Warning);

                if (result == MessageBoxResult.Yes)
                {
                    SelectedFile = fileToClose;
                    SaveFile();
                }
                else if (result == MessageBoxResult.Cancel)
                {
                    return;
                }
            }

            OpenFiles.Remove(fileToClose);
        }

        private void CloseAllFiles()
        {
            var filesToClose = OpenFiles.ToList();

            foreach (var file in filesToClose)
            {
                SelectedFile = file; 

                if (file.IsDirty)
                {
                    var result = MessageBox.Show(
                        $"Fișierul '{file.Title}' are modificări nesalvate. Doriți să îl salvați înainte de închidere?", 
                        "Salvare fișier", 
                        MessageBoxButton.YesNoCancel, 
                        MessageBoxImage.Warning);

                    if (result == MessageBoxResult.Yes)
                    {
                        SaveFile(); 
                    }
                    else if (result == MessageBoxResult.Cancel)
                    {
                        return; 
                    }
                }

                OpenFiles.Remove(file);
            }
        }
        private void ShowAboutWindow()
        {
            AboutWindow aboutWindow = new AboutWindow();
            aboutWindow.ShowDialog();
        }

        private void ShowFindReplaceWindow()
        {
            FindReplaceWindow findWindow = new FindReplaceWindow();
            findWindow.DataContext = this; 
            findWindow.Show();
        }
        private void ExecuteFind()
        {
            if (string.IsNullOrEmpty(SearchText)) return;

            int totalOccurrences = 0;

            if (SearchAllTabs)
            {
                foreach (var file in OpenFiles)
                {
                    if (!string.IsNullOrEmpty(file.Content))
                    {
                        totalOccurrences += (file.Content.Length - file.Content.Replace(SearchText, "").Length) / SearchText.Length;
                    }
                }
                MessageBox.Show($"Cuvântul '{SearchText}' a fost găsit de {totalOccurrences} ori în toate tab-urile.", "Find Result");
            }
            else if (SelectedFile != null && !string.IsNullOrEmpty(SelectedFile.Content))
            {
                totalOccurrences = (SelectedFile.Content.Length - SelectedFile.Content.Replace(SearchText, "").Length) / SearchText.Length;
                MessageBox.Show($"Cuvântul '{SearchText}' a fost găsit de {totalOccurrences} ori în tab-ul curent.", "Find Result");
            }
        }

        private void ExecuteReplace()
        {
            if (string.IsNullOrEmpty(SearchText) || ReplaceText == null) return;

            if (SearchAllTabs)
            {
                foreach (var file in OpenFiles)
                {
                    if (!string.IsNullOrEmpty(file.Content))
                    {
                        int index = file.Content.IndexOf(SearchText);
                        if (index >= 0)
                        {
                            file.Content = file.Content.Remove(index, SearchText.Length).Insert(index, ReplaceText);
                        }
                    }
                }
            }
            else if (SelectedFile != null && !string.IsNullOrEmpty(SelectedFile.Content))
            {
                int index = SelectedFile.Content.IndexOf(SearchText);
                if (index >= 0)
                {
                    SelectedFile.Content = SelectedFile.Content.Remove(index, SearchText.Length).Insert(index, ReplaceText);
                }
            }
        }

        private void ExecuteReplaceAll()
        {
            if (string.IsNullOrEmpty(SearchText) || ReplaceText == null) return;

            if (SearchAllTabs)
            {
                foreach (var file in OpenFiles)
                {
                    if (!string.IsNullOrEmpty(file.Content) && file.Content.Contains(SearchText))
                    {
                        file.Content = file.Content.Replace(SearchText, ReplaceText);
                    }
                }
            }
            else if (SelectedFile != null && !string.IsNullOrEmpty(SelectedFile.Content))
            {
                if (SelectedFile.Content.Contains(SearchText))
                {
                    SelectedFile.Content = SelectedFile.Content.Replace(SearchText, ReplaceText);
                }
            }
        }
    }
}