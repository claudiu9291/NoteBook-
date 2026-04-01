using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;

namespace Tema_1_MAP 
{
    public enum NodeType { Drive, Folder, File }

    public class DirectoryItemViewModel : ObservableObject
    {
        public string Name { get; set; }
        public string FullPath { get; set; }
        public NodeType Type { get; set; }

        public ObservableCollection<DirectoryItemViewModel> Children { get; set; }

        private bool _isExpanded;
        public bool IsExpanded
        {
            get => _isExpanded;
            set
            {
                if (_isExpanded != value)
                {
                    _isExpanded = value;
                    OnPropertyChanged();
                    if (_isExpanded) LoadChildren();
                }
            }
        }

        public DirectoryItemViewModel(string fullPath, NodeType type)
        {
            FullPath = fullPath;
            Type = type;
            Name = type == NodeType.Drive ? fullPath : Path.GetFileName(fullPath);
            Children = new ObservableCollection<DirectoryItemViewModel>();

            if (Type != NodeType.File)
            {
                Children.Add(new DirectoryItemViewModel("Loading...", NodeType.File));
            }
        }

        private void LoadChildren()
        {
            Children.Clear();

            try
            {
                if (Type == NodeType.File) return;

                var dirs = Directory.GetDirectories(FullPath);
                foreach (var dir in dirs)
                {
                    Children.Add(new DirectoryItemViewModel(dir, NodeType.Folder));
                }

                var files = Directory.GetFiles(FullPath);
                foreach (var file in files)
                {
                    Children.Add(new DirectoryItemViewModel(file, NodeType.File));
                }
            }
            catch (UnauthorizedAccessException)
            {
            }
        }
    }
}