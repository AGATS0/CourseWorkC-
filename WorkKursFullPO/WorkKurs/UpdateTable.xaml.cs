using MySql.Data.MySqlClient;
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
    public partial class UpdateTable : Window
    {
        public UpdateTable(int id1)
        {
            InitializeComponent();
            Select(id1);
        }

        private void Select(int id1)
        {
            boxForIdUpdateTable.Text = id1.ToString();

            DatabaseContexts context = null;
            try
            {
                context = new DatabaseContexts();

                Tables table = context.tables.FirstOrDefault(t => t.tableId == id1);

                if (table != null)
                {
                    boxForNumberTable.Text = table.numberTable.ToString(); 
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки данных: {ex.Message}");
            }
            finally
            {
                context?.Dispose();
            }
        }

        private void Button_Update_Table_Click(object sender, RoutedEventArgs e)
        {
            DatabaseContexts context = null;

            try
            {
                context = new DatabaseContexts();

                int id1 = Convert.ToInt32(boxForIdUpdateTable.Text);

                Tables table = context.tables.FirstOrDefault(t => t.tableId == id1);

                if (table != null)
                {
                    table.numberTable = Convert.ToInt32(boxForNumberTable.Text);

                    var entity = context.tables.FirstOrDefault(t => t.numberTable == table.numberTable);
                    if (entity == null)
                    {
                        context.SaveChanges();
                        MessageBox.Show("Данные стола успешно изменены в базе!");
                        this.Close();
                    }
                    else
                    {
                        MessageBox.Show("Столик с таким номером уже существует");
                    }  
                }
                else
                {
                    MessageBox.Show("Стол не найден в базе!");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка: {ex.Message}");
            }
            finally
            {
                context?.Dispose();
            }
        }

        private void boxForNumberTable_TextChanged(object sender, TextChangedEventArgs e)
        {
            string checkedNumber = "";

            for (int i = 0; i < boxForNumberTable.Text.Length; i++)
            {
                if (Int32.TryParse(boxForNumberTable.Text[i].ToString(), out int num))
                    checkedNumber += boxForNumberTable.Text[i];
            }

            int caretIndex = boxForNumberTable.CaretIndex;
            boxForNumberTable.Text = checkedNumber;

            if (string.IsNullOrEmpty(boxForNumberTable.Text))
                boxForNumberTable.Text = "";

            boxForNumberTable.CaretIndex = Math.Min(caretIndex, boxForNumberTable.Text.Length);
        }
    }
}
