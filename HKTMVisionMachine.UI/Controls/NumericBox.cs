using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace HKTMVisionMachine.UI.Controls
{
    public class NumericBox : UserControl
    {
        public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
            nameof(Value),
            typeof(int),
            typeof(NumericBox),
            new PropertyMetadata(0, OnValuePropertyChanged));

        private readonly TextBox _input;
        private bool _updating;

        public event EventHandler ValueChanged;

        public NumericBox()
        {
            MinWidth = 52;
            Height = 26;

            var grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(16) });

            _input = new TextBox
            {
                Background = new SolidColorBrush(Color.FromRgb(7, 15, 22)),
                Foreground = new SolidColorBrush(Color.FromRgb(230, 238, 244)),
                BorderBrush = new SolidColorBrush(Color.FromRgb(58, 80, 92)),
                BorderThickness = new Thickness(1),
                Padding = new Thickness(4, 2, 2, 2),
                FontFamily = new FontFamily("Segoe UI"),
                FontSize = 12,
                CaretBrush = Brushes.White,
                VerticalContentAlignment = VerticalAlignment.Center
            };
            _input.TextChanged += Input_TextChanged;
            Grid.SetColumn(_input, 0);

            var buttons = new Grid();
            buttons.RowDefinitions.Add(new RowDefinition());
            buttons.RowDefinitions.Add(new RowDefinition());
            var up = CreateStepButton("▲", 1);
            var down = CreateStepButton("▼", -1);
            Grid.SetRow(up, 0);
            Grid.SetRow(down, 1);
            buttons.Children.Add(up);
            buttons.Children.Add(down);
            Grid.SetColumn(buttons, 1);

            grid.Children.Add(_input);
            grid.Children.Add(buttons);
            Content = grid;
            Minimum = 0;
            Maximum = 100;
            SyncText();
        }

        public int Minimum { get; set; }

        public int Maximum { get; set; }

        public int Value
        {
            get { return (int)GetValue(ValueProperty); }
            set { SetValue(ValueProperty, value); }
        }

        private Button CreateStepButton(string text, int delta)
        {
            var button = new Button
            {
                Content = text,
                FontSize = 7,
                Padding = new Thickness(0),
                Margin = new Thickness(1, 0, 0, 0),
                Background = new SolidColorBrush(Color.FromRgb(29, 45, 54)),
                Foreground = Brushes.White,
                BorderThickness = new Thickness(0)
            };
            button.Click += (_, __) => SetValueClamped(Value + delta);
            return button;
        }

        private void Input_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (_updating)
            {
                return;
            }

            int parsed;
            if (int.TryParse(_input.Text, out parsed))
            {
                SetValueClamped(parsed);
            }
        }

        private void SetValueClamped(int value)
        {
            if (value < Minimum)
            {
                value = Minimum;
            }

            if (value > Maximum)
            {
                value = Maximum;
            }

            Value = value;
        }

        private static void OnValuePropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var box = (NumericBox)d;
            box.SyncText();
            var handler = box.ValueChanged;
            if (handler != null)
            {
                handler(box, EventArgs.Empty);
            }
        }

        private void SyncText()
        {
            if (_input == null)
            {
                return;
            }

            _updating = true;
            _input.Text = Value.ToString();
            _updating = false;
        }
    }
}
