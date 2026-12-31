using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media;

namespace Island;

static class Ui
{
    public static readonly ResourceDictionary Styles = (ResourceDictionary)XamlReader.Parse("""
    <ResourceDictionary xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
      <Style x:Key="btn" TargetType="Button">
        <Setter Property="Background" Value="#14808080"/><Setter Property="Foreground" Value="{DynamicResource fg}"/>
        <Setter Property="Template"><Setter.Value><ControlTemplate TargetType="Button">
          <Border x:Name="b" Background="{TemplateBinding Background}" BorderBrush="#30808080" BorderThickness="1" CornerRadius="6" Padding="11,7">
            <ContentPresenter HorizontalAlignment="Center"/></Border>
          <ControlTemplate.Triggers><Trigger Property="IsMouseOver" Value="True"><Setter TargetName="b" Property="Opacity" Value="0.75"/></Trigger></ControlTemplate.Triggers>
        </ControlTemplate></Setter.Value></Setter>
      </Style>
      <Style x:Key="chip" TargetType="CheckBox">
        <Setter Property="Foreground" Value="{DynamicResource fg}"/>
        <Setter Property="Template"><Setter.Value><ControlTemplate TargetType="CheckBox">
          <Border x:Name="b" Background="#14808080" CornerRadius="6" Width="34" Height="30" Margin="3">
            <ContentPresenter HorizontalAlignment="Center" VerticalAlignment="Center"/></Border>
          <ControlTemplate.Triggers><Trigger Property="IsChecked" Value="True"><Setter TargetName="b" Property="Background" Value="#66005FB8"/></Trigger></ControlTemplate.Triggers>
        </ControlTemplate></Setter.Value></Setter>
      </Style>
      <Style TargetType="TextBox">
        <Setter Property="Foreground" Value="{DynamicResource fg}"/><Setter Property="CaretBrush" Value="{DynamicResource fg}"/>
        <Setter Property="Template"><Setter.Value><ControlTemplate TargetType="TextBox">
          <Border Background="#14808080" CornerRadius="6" Padding="8,6"><ScrollViewer x:Name="PART_ContentHost"/></Border>
        </ControlTemplate></Setter.Value></Setter>
      </Style>
    </ResourceDictionary>
    """);

    static Ui() => Styles["fg"] = Theme.Text;

    public static Button Button(string text, Action click)
    {
        var b = new Button { Content = text, Style = (Style)Styles["btn"], Margin = new Thickness(3), Foreground = Theme.Text };
        b.Click += (_, _) => click();
        return b;
    }

    public static Button Primary(string text, Action click)
    {
        var b = Button(text, click);
        b.Background = Theme.Accent;
        b.Foreground = Brushes.White;
        return b;
    }

    public static Border Card(params UIElement[] items)
    {
        var p = new StackPanel();
        foreach (var i in items) p.Children.Add(i);
        return new Border { Background = Theme.Card, CornerRadius = new CornerRadius(8), Padding = new Thickness(10), Margin = new Thickness(0, 4, 0, 4), Child = p };
    }

    public static TextBlock Text(string text = "", double size = 13, Brush? color = null) => new()
    {
        Text = text, FontSize = size, Foreground = color ?? Theme.Text,
        TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center
    };

    public static StackPanel Row(params UIElement[] items)
    {
        var p = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center };
        foreach (var i in items) p.Children.Add(i);
        return p;
    }
}
