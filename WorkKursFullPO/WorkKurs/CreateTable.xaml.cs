using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using WorkKurs.Contexts;
using WorkKurs.Models;

namespace WorkKurs
{
    /// <summary>
    /// Логика взаимодействия для CreateTable.xaml
    /// </summary>
    public partial class CreateTable : Window
    {
        public CreateTable()
        {
            InitializeComponent();
        }

        private void Button_Insert(object sender, RoutedEventArgs e)
        {
            DatabaseContexts context = null;

            try
            {
                context = new DatabaseContexts();

                Tables newTable = new Tables();

                newTable.numberTable = Convert.ToInt32(TextboxForNumberTable.Text);

                var entity = context.tables.FirstOrDefault(t => t.numberTable == newTable.numberTable);

                if (entity == null)
                {
                    context.tables.Add(newTable);
                    context.SaveChanges();

                    MessageBox.Show("Столик успешно добавлен!");
                    this.Close();
                }
                else
                {
                    MessageBox.Show("Столик с таким номером уже существует");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка: {ex.Message}");
            }
        }

        private void TextboxForNumberTable_TextChanged(object sender, TextChangedEventArgs e)
        {
            string checkedNumber = "";

            for (int i = 0; i < TextboxForNumberTable.Text.Length; i++)
            {
                if (Int32.TryParse(TextboxForNumberTable.Text[i].ToString(), out int num))
                    checkedNumber += TextboxForNumberTable.Text[i];
            }
            TextboxForNumberTable.Text = checkedNumber;
            if (TextboxForNumberTable.Text == " ")
                TextboxForNumberTable.Text = "";
        }
    }
}

//newTable.checkBron = (bool)checkBron.IsChecked;

//DateTime selectedDate = dataBronTable.SelectedDate.Value;
//string selectedTime = (timeBronTable.SelectedItem as ComboBoxItem)?.Content.ToString();

//// Объединяем дату и время
//if (!string.IsNullOrEmpty(selectedTime) && TimeSpan.TryParse(selectedTime, out TimeSpan time))
//{
//    newTable.date = selectedDate.Date + time;
//}
//else
//{
//    newTable.date = selectedDate; // Если время не выбрано, используем только дату
//}

/*
 <DatePicker x:Name="dataBronTable" HorizontalAlignment="Left" Height="28" Margin="36,217,0,0" VerticalAlignment="Top" Width="147"/>
 * 
<ComboBox x:Name="timeBronTable" SelectedValuePath="Content"  HorizontalAlignment="Left" Height="28" Margin="36,265,0,0" VerticalAlignment="Top" Width="147">
<ComboBoxItem>09:00</ComboBoxItem>
<ComboBoxItem>10:00</ComboBoxItem>
<ComboBoxItem>11:00</ComboBoxItem>
<ComboBoxItem>12:00</ComboBoxItem>
<ComboBoxItem>13:00</ComboBoxItem>
<ComboBoxItem>14:00</ComboBoxItem>
<ComboBoxItem>15:00</ComboBoxItem>
<ComboBoxItem>16:00</ComboBoxItem>
<ComboBoxItem>17:00</ComboBoxItem>
<ComboBoxItem>18:00</ComboBoxItem>
<ComboBoxItem>19:00</ComboBoxItem>
<ComboBoxItem>20:00</ComboBoxItem>
<ComboBoxItem>21:00</ComboBoxItem>
<ComboBoxItem>22:00</ComboBoxItem>
</ComboBox>

 */
