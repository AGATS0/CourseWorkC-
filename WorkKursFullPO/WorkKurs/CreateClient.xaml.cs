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
    /// Логика взаимодействия для CreateClient.xaml
    /// </summary>
    public partial class CreateClient : Window
    {
        public CreateClient()
        {
            InitializeComponent();
        }

        private void Button_Insert(object sender, RoutedEventArgs e)
        {
            DatabaseContexts context = null;

            try
            {
                context = new DatabaseContexts();

                Clients newClient = new Clients();

                newClient.clientFIO = BoxForFio.Text;
                newClient.phone = BoxForPhone.Text;
                newClient.email = BoxForEmail.Text;

                var entity = context.clients.FirstOrDefault(c => c.email == newClient.email);
                var entity1 = context.clients.FirstOrDefault(c => c.phone == newClient.phone);

                if (entity == null && entity1 == null)
                {
                    context.clients.Add(newClient);
                    context.SaveChanges();

                    MessageBox.Show("Клиент успешно добавлен!");
                    this.Close();
                }
                else
                {
                    MessageBox.Show("Клиент с таким номером или почтой уже существует");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка: {ex.Message}");
            }
        }

        private void BoxForPhone_TextChanged(object sender, TextChangedEventArgs e)
        {
            string checkedNumber = "";

            for (int i = 0; i < BoxForPhone.Text.Length; i++)
            {
                if (Int32.TryParse(BoxForPhone.Text[i].ToString(), out int num))
                    checkedNumber += BoxForPhone.Text[i];
            }
            BoxForPhone.Text = checkedNumber;
            if (BoxForPhone.Text == " ")
                BoxForPhone.Text = "";
        }

        private void BoxForPhone_TextChanged_1(object sender, TextChangedEventArgs e)
        {

        }
    }
}
