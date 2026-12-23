// Copyright (c) Timofei Zhakov. All rights reserved.

using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Windows.ApplicationModel.Core;
using Windows.Storage;
using Windows.UI.Core;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;

namespace MrBoom
{
    public class NameGenerator
    {
        private List<string> names = new List<string>();

        public NameGenerator(Random random)
        {
        }

        public string GenerateName(int index)
        {
            return index < names.Count ? names[index] : string.Empty;
        }

        public async Task InitializeAsync()
        {
            names = await LoadNamesAsync();
        }

        public async Task<List<string>> LoadNamesAsync()
        {
            var file = await ApplicationData.Current.LocalFolder.TryGetItemAsync("names.txt") as StorageFile;
            if (file == null)
                return new List<string>();

            return new List<string>(await FileIO.ReadLinesAsync(file));
        }

        // Show native text entry so both a keyboard and the Windows gamepad keyboard work.
        public async Task<string> EditNameAsync(int index)
        {
            var completion = new TaskCompletionSource<string>();
            await CoreApplication.MainView.CoreWindow.Dispatcher.RunAsync(CoreDispatcherPriority.Normal, async () =>
            {
                try
                {
                    await InitializeAsync();
                    var input = new TextBox
                    {
                        Text = GenerateName(index),
                        MaxLength = 8,
                        PlaceholderText = "Wpisz imię"
                    };
                    var error = new TextBlock { TextWrapping = TextWrapping.Wrap };
                    var content = new StackPanel { Spacing = 12 };
                    content.Children.Add(new TextBlock
                    {
                        Text = "Zmień zapisane imię lub wpisz nowe. Maksymalnie 8 znaków: litery a-z, cyfry, spacje, kropka i myślnik.",
                        TextWrapping = TextWrapping.Wrap
                    });
                    content.Children.Add(input);
                    content.Children.Add(error);
                    var dialog = new ContentDialog
                    {
                        Title = "Imię gracza " + (index + 1),
                        Content = content,
                        PrimaryButtonText = "Zapisz i dołącz",
                        CloseButtonText = "Anuluj",
                        DefaultButton = ContentDialogButton.Primary
                    };
                    bool enterSubmitted = false;
                    input.KeyDown += (sender, args) =>
                    {
                        if (args.Key == Windows.System.VirtualKey.Enter)
                        {
                            args.Handled = true;
                            enterSubmitted = true;
                            dialog.Hide();
                        }
                    };
                    dialog.Opened += (sender, args) =>
                    {
                        input.Focus(FocusState.Programmatic);
                        input.SelectAll();
                    };

                    while (true)
                    {
                        enterSubmitted = false;
                        var action = await dialog.ShowAsync();
                        if (action != ContentDialogResult.Primary && !enterSubmitted) break;
                        var name = input.Text.Trim().ToLowerInvariant();
                        if (!IsValidName(name))
                        {
                            error.Text = "Wpisz od 1 do 8 znaków: a-z, 0-9, spacja, kropka lub myślnik.";
                            continue;
                        }

                        try
                        {
                            var updated = new List<string>(names);
                            while (updated.Count <= index)
                                updated.Add("player" + (updated.Count + 1));
                            updated[index] = name;
                            var folder = ApplicationData.Current.LocalFolder;
                            var file = await folder.CreateFileAsync("names.tmp", CreationCollisionOption.ReplaceExisting);
                            await FileIO.WriteLinesAsync(file, updated);
                            await file.MoveAsync(folder, "names.txt", NameCollisionOption.ReplaceExisting);
                            names = updated;
                            completion.SetResult(name);
                            return;
                        }
                        catch (Exception)
                        {
                            error.Text = "Nie udało się zapisać names.txt. Spróbuj ponownie lub anuluj.";
                        }
                    }
                    completion.SetResult(null);
                }
                catch (Exception)
                {
                    await new ContentDialog
                    {
                        Title = "Nie można odczytać imion",
                        Content = "Nie udało się odczytać names.txt. Sprawdź plik i spróbuj ponownie. Zapisane imiona nie zostały zmienione.",
                        CloseButtonText = "OK"
                    }.ShowAsync();
                    completion.TrySetResult(null);
                }
            });
            return await completion.Task;
        }

        private static bool IsValidName(string name)
        {
            if (name.Length == 0 || name.Length > 8)
                return false;
            foreach (char character in name)
            {
                if (!(character >= 'a' && character <= 'z') &&
                    !(character >= '0' && character <= '9') &&
                    character != ' ' && character != '.' && character != '-')
                    return false;
            }
            return true;
        }
    }
}
