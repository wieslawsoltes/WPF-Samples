// // Copyright (c) Microsoft. All rights reserved.
// // Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System;
using System.IO;
using System.Windows;
using System.Windows.Data;

namespace PhotoViewerDemo
{
    /// <summary>
    ///     Interaction logic for MainWindow.xaml
    /// </summary>
    public sealed partial class MainWindow : Window
    {
        public PhotoCollection Photos;

        private static string ResolveImagesDirectory()
        {
            string[] candidates =
            {
                Path.Combine(Environment.CurrentDirectory, "Images"),
                Path.Combine(Environment.CurrentDirectory, "images"),
                Path.Combine(AppContext.BaseDirectory, "Images"),
                Path.Combine(AppContext.BaseDirectory, "images"),
                Path.Combine("..", "..", "..", "Images")
            };
            foreach (var dir in candidates)
            {
                if (Directory.Exists(dir))
                {
                    return dir;
                }
            }
            return Path.Combine(Environment.CurrentDirectory, "Images");
        }

        public MainWindow()
        {
            InitializeComponent();
            Photos = (PhotoCollection) (Application.Current.Resources["Photos"] as ObjectDataProvider)?.Data;
            Photos.Path = ResolveImagesDirectory();
        }

        private void OnPhotoClick(object sender, RoutedEventArgs e)
        {
            var pvWindow = new PhotoViewer {SelectedPhoto = (Photo) PhotosListBox.SelectedItem};
            pvWindow.Show();
        }

        private void EditPhoto(object sender, RoutedEventArgs e)
        {
            var pvWindow = new PhotoViewer {SelectedPhoto = (Photo) PhotosListBox.SelectedItem};
            pvWindow.Show();
        }

        private void OnImagesDirChangeClick(object sender, RoutedEventArgs e)
        {
            Photos.Path = ImagesDir.Text;
        }

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            ImagesDir.Text = Photos?.Path ?? ResolveImagesDirectory();
        }
    }
}