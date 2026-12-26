using Avalonia.Threading;
using BuildSoft.OscCore;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SaveOSC.OSC;
using SaveOSC.SQL_Integration;
using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Threading;

namespace SaveOSC.ViewModels
{

    // UI for Category parameters
    public partial class CategoryParameterItem : ObservableObject
    {
        private readonly CategoryItem _owner;

        [ObservableProperty]
        public partial string Address { get; set; } = string.Empty;

        public CategoryParameterItem()
        {
            _owner = null!;
        }

        internal CategoryParameterItem(CategoryItem owner, string address)
        {
            _owner = owner;
            Address = address;
        }

        [RelayCommand]
        private void Remove()
        {
            _owner.Inner.RemoveParameter(Address);
        }
    }


    // UI of saved OSC category box.
    public partial class CategoryItem : ObservableObject
    {
        private readonly Category _inner;

        [ObservableProperty]
        public partial string Name { get; set; } = string.Empty;

        [ObservableProperty]
        public partial bool IsExpanded { get; set; }

        [ObservableProperty]
        public partial string NewParameterAddress { get; set; } = string.Empty;

        // True while the category name is being edited inline
        [ObservableProperty]
        public partial bool IsRenaming { get; set; }

        // Copy of the name shown in the inline rename text box
        [ObservableProperty]
        public partial string RenameDraft { get; set; } = string.Empty;

        public ObservableCollection<CategoryParameterItem> Parameters { get; } = new();

        internal Category Inner => _inner;

        public CategoryItem(Category inner)
        {
            _inner = inner;
            Name = inner.Name;

            foreach (var address in inner.GetParameterAddresses())
                Parameters.Add(new CategoryParameterItem(this, address));

            _inner.ParametersChanged += OnInnerParametersChanged;
        }

        [RelayCommand]
        private void AddParameter()
        {
            string address = (NewParameterAddress ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(address)) return;
            if (!address.StartsWith("/")) address = "/" + address;

            if (Parameters.Any(param => param.Address == address)) return;

            _inner.AddParameter(address);
            NewParameterAddress = string.Empty;
            IsExpanded = true;
        }

        [RelayCommand]
        private void DeleteCategory()
        {
            var vm = this.OwnerViewModel;
            vm?.DeleteCategoryByName(Name);
        }


        // Inline rename: shows a text box in place of the category name.
        [RelayCommand]
        private void RenameCategory()
        {
            RenameDraft = Name;
            IsRenaming = true;
        }

        // Commits the inline rename via the owning view-model
        [RelayCommand]
        private void CommitRename()
        {
            var newName = RenameDraft;
            IsRenaming = false;
            OwnerViewModel?.RenameCategoryRequested(this, newName);
        }


        // Aborts the inline rename, leaving the original name
        [RelayCommand]
        private void CancelRename()
        {
            RenameDraft = Name;
            IsRenaming = false;
        }

        internal MainViewModel? OwnerViewModel { get; set; }

        private void OnInnerParametersChanged()
        {
            Dispatcher.UIThread.Post(SyncParameters);
        }

        private void SyncParameters()
        {
            var current = Parameters.Select(param => param.Address).ToHashSet();
            var wanted = _inner.GetParameterAddresses().ToHashSet();

            foreach (var p in Parameters.ToList())
            {
                if (!wanted.Contains(p.Address))
                    Parameters.Remove(p);
            }

            foreach (var address in wanted)
            {
                if (!current.Contains(address))
                    Parameters.Add(new CategoryParameterItem(this, address));
            }
        }

        public void ToggleExpand() => IsExpanded = !IsExpanded;

        internal void Dispose(bool deleteDatabaseFiles = false)
        {
            _inner.ParametersChanged -= OnInnerParametersChanged;
            _inner.Dispose(deleteDatabaseFiles);
        }
    }

    public partial class MainViewModel : ViewModelBase
    {
        private readonly OSC_Communication _osc;
        private readonly PreviewWindow _preview;

        public MainViewModel(OSC_Communication osc, PreviewWindow preview)
        {
            _osc = osc;
            _preview = preview;

            LoadCategoriesFromDisk();
            InitPreviewCount();
        }

        #region Categories

        private static string CategoryDirectory =>
            Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "SaveOSC_Categories");

        private void LoadCategoriesFromDisk()
        {
            if (!Directory.Exists(CategoryDirectory)) return;

            foreach (var file in Directory.EnumerateFiles(CategoryDirectory, "*.db"))
            {
                string name = Path.GetFileNameWithoutExtension(file);

                // prevents potential invalid category from crashing program
                try
                {
                    var category = new Category(name, _osc);
                    var item = new CategoryItem(category);
                    item.OwnerViewModel = this;
                    Categories.Add(item);
                }
                catch (Exception error)
                {
                    System.Diagnostics.Debug.WriteLine($"Failed to load category '{name}': {error.Message}");
                }
            }
        }

        internal void DeleteCategoryByName(string name)
        {
            var item = Categories.FirstOrDefault(category => string.Equals(category.Name, name, StringComparison.OrdinalIgnoreCase));
            if (item == null) return;

            Categories.Remove(item);
            item.Dispose(deleteDatabaseFiles: true);
            StatusMessage = $"Deleted category '{name}'.";
        }

        [ObservableProperty]
        public partial string StatusMessage { get; set; } = string.Empty;


        // Commits inline rename: validates the new name, renames the category,table,.SQLIte file, and updates UI
        internal void RenameCategoryRequested(CategoryItem item, string newName)
        {
            newName = (newName ?? string.Empty).Trim();
            if (newName.Length == 0 || string.Equals(newName, item.Name, StringComparison.OrdinalIgnoreCase))
                return;

            if (Categories.Any(category => !ReferenceEquals(category, item)
                    && string.Equals(category.Name, newName, StringComparison.OrdinalIgnoreCase)))
            {
                StatusMessage = $"A category named '{newName}' already exists.";
                return;
            }

            try
            {
                item.Inner.Rename(newName);

                // Keeps UI name in sync with the domain name.
                item.Name = newName;
                StatusMessage = $"Renamed category to '{newName}'.";
            }
            catch (Exception error)
            {
                StatusMessage = $"Rename failed: {error.Message}";
            }
        }

        public void ImportCategory(string sourcePath)
        {
            string? destinationPath = null;
            try
            {
                string name = SQLite_Connection.FindCategoryTable(sourcePath);
                if (name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 || name is "." or "..")
                {
                    StatusMessage = "The category name in this database cannot be used as a file name.";
                    return;
                }

                if (Categories.Any(c => string.Equals(c.Name, name, StringComparison.OrdinalIgnoreCase)))
                {
                    StatusMessage = $"A category named '{name}' already exists.";
                    return;
                }

                Directory.CreateDirectory(CategoryDirectory);
                destinationPath = Path.Combine(CategoryDirectory, $"{name}.db");
                if (File.Exists(destinationPath))
                {
                    StatusMessage = $"A database for '{name}' already exists.";
                    return;
                }

                SQLite_Connection.CopyDatabase(sourcePath, destinationPath);
                var category = new Category(name, _osc);
                var item = new CategoryItem(category) { OwnerViewModel = this };
                Categories.Add(item);
                item.IsExpanded = true;
                StatusMessage = $"Imported category '{name}'.";
            }
            catch (Exception error)
            {
                if (destinationPath != null && File.Exists(destinationPath))
                    File.Delete(destinationPath);
                StatusMessage = $"Import failed: {error.Message}";
            }
        }

        [ObservableProperty]
        public partial ObservableCollection<CategoryItem> Categories { get; set; } = new();

        [ObservableProperty]
        public partial string NewCategoryName { get; set; } = string.Empty;

        [RelayCommand]
        private void AddCategory()
        {
            string name = (NewCategoryName ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(name)) return;

            if (Categories.Any(category => string.Equals(category.Name, name, StringComparison.OrdinalIgnoreCase)))
                return;

            var category = new Category(name, _osc);
            var item = new CategoryItem(category);
            item.OwnerViewModel = this;
            item.IsExpanded = true;
            Categories.Add(item);
            NewCategoryName = string.Empty;
        }

        #endregion

        #region Preview

        public System.Collections.ObjectModel.ObservableCollection<PreviewItem> PreviewItems => _preview.Items;

        [ObservableProperty]
        public partial string PreviewCount { get; set; } = "0 parameters";

        private void InitPreviewCount()
        {
            _preview.PreviewUpdated += () =>
            {
                Dispatcher.UIThread.Post(() =>
                {
                    PreviewCount = $"{_preview.Items.Count} parameter(s) received";
                });
            };
            PreviewCount = $"{_preview.Items.Count} parameter(s) received";
        }

        [RelayCommand]
        private void ClearPreview()
        {
            _preview.Clear();
        }

        // Drives root Grid's IsEnabled so the GUI is disabled when minimized
        [ObservableProperty]
        public partial bool IsContentEnabled { get; set; } = true;

  
        // When minimized: pause the OSC preview
        public void SetMinimized(bool minimized)
        {
            IsContentEnabled = !minimized;
            if (minimized) _preview.Pause();
            else           _preview.Resume();
        }

        #endregion
    }
}
