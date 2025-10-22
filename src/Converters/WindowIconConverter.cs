using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace aspire_webview2_wpf;

[ValueConversion(typeof(string), typeof(ImageSource))]
public sealed class WindowIconConverter : DependencyObject, IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is string { Length: > 0 } url)
        {
            try
            {
                return BitmapFrame.Create(new Uri(url, UriKind.RelativeOrAbsolute));
            }
            catch { }
        }
        return default!;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotSupportedException("one-way only");
    }
}