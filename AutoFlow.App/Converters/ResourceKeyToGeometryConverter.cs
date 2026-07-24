using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;

namespace AutoFlow.App.Converters;

/// <summary>
/// 将资源键字符串转换为 Geometry 对象。
/// 用于 NavigationItem.GlyphGeometry 等场景，
/// 通过资源键动态查找 XAML 中定义的 StreamGeometry。
/// </summary>
public sealed class ResourceKeyToGeometryConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is string key && !string.IsNullOrEmpty(key))
        {
            return Application.Current.TryFindResource(key) as Geometry;
        }
        return null;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}
