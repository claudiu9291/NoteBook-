public class FileViewModel : ObservableObject
{
    private string _title;
    private string _content;
    private string _filePath;
    private bool _isDirty; 

    public string Title
    {
        get => _isDirty ? $"{_title} *" : _title;
        set
        {
            _title = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(Title));
        }
    }

    public string Content
    {
        get => _content;
        set
        {
            _content = value;
            IsDirty = true; 
            OnPropertyChanged();
        }
    }

    public bool IsDirty
    {
        get => _isDirty;
        set
        {
            _isDirty = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(Title)); 
        }
    }

    public string FilePath
    {
        get => _filePath;
        set { _filePath = value; OnPropertyChanged(); }
    }
    private bool _isReadOnly;
    public bool IsReadOnly
    {
        get => _isReadOnly;
        set { _isReadOnly = value; OnPropertyChanged(); }
    }
}