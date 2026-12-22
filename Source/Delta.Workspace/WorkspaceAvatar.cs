using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using Delta.Workspace.Data;

namespace Delta.Workspace;

internal static class WorkspaceAvatar
{
    public static async Task<byte[]?> PhotoAsync(SqlBacklogStore store, int scrumUserId)
    {
        if (App.Workspace is null) return null;
        var rows = store.Read("SELECT ProfileUserId FROM Users WHERE Id=@id", ("@id", scrumUserId));
        if (rows.Rows.Count == 0 || rows.Rows[0][0] is not int profileId) return null;
        return (await App.Workspace.Users.GetPhotoAsync(profileId))?.Data;
    }

    public static FrameworkElement Create(string? name, double size, Func<Task<byte[]?>>? load = null)
    {
        var frame = new Grid { Width=size, Height=size, ClipToBounds=true, ToolTip=name };
        var circle = new Ellipse();
        circle.SetResourceReference(Shape.FillProperty, "Accent");
        frame.Children.Add(circle);
        frame.Children.Add(new TextBlock
        {
            Text=string.IsNullOrWhiteSpace(name) ? "?" : name.Trim()[..1].ToUpperInvariant(),
            Foreground=Brushes.White, FontWeight=FontWeights.Bold, FontSize=size*0.42,
            HorizontalAlignment=HorizontalAlignment.Center, VerticalAlignment=VerticalAlignment.Center
        });
        if (load is not null)
        {
            frame.Loaded += async (_, _) =>
            {
                try
                {
                    var bytes = await load();
                    if (bytes is not { Length: > 0 }) return;
                    using var stream = new MemoryStream(bytes);
                    var image = new BitmapImage();
                    image.BeginInit();
                    image.CacheOption = BitmapCacheOption.OnLoad;
                    image.StreamSource = stream;
                    image.EndInit();
                    circle.Fill = new ImageBrush(image)
                    {
                        Stretch=Stretch.UniformToFill, AlignmentX=AlignmentX.Center, AlignmentY=AlignmentY.Top
                    };
                    frame.Children[1].Visibility = Visibility.Collapsed;
                }
                catch { /* Keep initials when the photo cannot be displayed. */ }
            };
        }
        return frame;
    }
}
