using System;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Windows.Forms;
using System.Threading.Tasks;

namespace UdpChat29lab
{
    public partial class Form1 : Form
    {
        private bool alive = false;
        private UdpClient client;

        private int localPort = 8001;
        private int remotePort = 8001;
        private int ttl = 20;
        private string host = "235.5.5.1";

        private IPAddress groupAddress;
        private string userName;

        public Form1()
        {
            InitializeComponent();
            loginButton.Enabled = true;
            logoutButton.Enabled = false;
            sendButton.Enabled = false;
            chatTextBox.ReadOnly = true;
            groupAddress = IPAddress.Parse(host);
        }

        private void loginButton_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(userNameTextBox.Text))
            {
                MessageBox.Show("Будь ласка, введіть ім'я користувача!", "Увага");
                return;
            }

            string inputHost = ShowInputDialog("Налаштування хоста", "Введіть IP-адресу для групового розсилання:", host);
            if (!string.IsNullOrWhiteSpace(inputHost) && IPAddress.TryParse(inputHost, out IPAddress parsedAddr))
            {
                host = inputHost;
                groupAddress = parsedAddr;
            }

            string inputPort = ShowInputDialog("Налаштування порту", "Введіть номер порту:", localPort.ToString());
            if (!string.IsNullOrWhiteSpace(inputPort) && int.TryParse(inputPort, out int parsedPort))
            {
                localPort = parsedPort;
                remotePort = parsedPort;
            }

            userName = userNameTextBox.Text;
            userNameTextBox.ReadOnly = true;

            try
            {
                try
                {
                    client = new UdpClient(localPort);
                }
                catch (SocketException)
                {
                    client = new UdpClient(localPort + 1);
                }

                client.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);
                client.JoinMulticastGroup(groupAddress, ttl);

                Task receiveTask = new Task(ReceiveMessages);
                receiveTask.Start();

                string message = userName + " увійшов(ла) до чату";
                byte[] data = Encoding.Unicode.GetBytes(message);

                client.Send(data, data.Length, host, remotePort);

                loginButton.Enabled = false;
                logoutButton.Enabled = true;
                sendButton.Enabled = true;
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message);
            }
        }

        private void ReceiveMessages()
        {
            alive = true;
            try
            {
                while (alive)
                {
                    IPEndPoint remoteIp = null;
                    byte[] data = client.Receive(ref remoteIp);
                    string message = Encoding.Unicode.GetString(data);

                    this.Invoke(new MethodInvoker(() =>
                    {
                        string time = DateTime.Now.ToShortTimeString();
                        chatTextBox.Text = time + " " + message + "\r\n" + chatTextBox.Text;
                    }));
                }
            }
            catch (ObjectDisposedException)
            {
                if (!alive) return;
                throw;
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message);
            }
        }

        private void sendButton_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(messageTextBox.Text)) return;

            try
            {
                string message = String.Format("{0}: {1}", userName, messageTextBox.Text);
                byte[] data = Encoding.Unicode.GetBytes(message);
                client.Send(data, data.Length, host, remotePort);
                messageTextBox.Clear();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message);
            }
        }

        private void logoutButton_Click(object sender, EventArgs e)
        {
            ExitChat();
        }

        private void ExitChat()
        {
            try
            {
                string message = userName + " залишає чат";
                byte[] data = Encoding.Unicode.GetBytes(message);
                client.Send(data, data.Length, host, remotePort);
                client.DropMulticastGroup(groupAddress);
                alive = false;
                client.Close();
            }
            catch { }

            loginButton.Enabled = true;
            logoutButton.Enabled = false;
            sendButton.Enabled = false;
            userNameTextBox.ReadOnly = false;
        }

        private void Form1_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (alive)
                ExitChat();
        }

        private void btnChangeFont_Click(object sender, EventArgs e)
        {
            using (FontDialog fontDialog = new FontDialog())
            {
                fontDialog.Font = chatTextBox.Font;
                if (fontDialog.ShowDialog() == DialogResult.OK)
                {
                    chatTextBox.Font = fontDialog.Font;
                    messageTextBox.Font = fontDialog.Font;
                }
            }
        }

        private void btnSaveLog_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(chatTextBox.Text))
            {
                MessageBox.Show("Історія чату порожня!", "Увага");
                return;
            }

            using (SaveFileDialog saveFileDialog = new SaveFileDialog())
            {
                saveFileDialog.Filter = "Текстові файли (*.txt)|*.txt";
                saveFileDialog.Title = "Зберегти лог чату";
                saveFileDialog.FileName = "chat_log.txt";

                if (saveFileDialog.ShowDialog() == DialogResult.OK)
                {
                    try
                    {
                        File.WriteAllText(saveFileDialog.FileName, chatTextBox.Text);
                        MessageBox.Show("Лог чату успішно збережено!", "Успіх", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"Помилка збереження файлу: {ex.Message}", "Помилка");
                    }
                }
            }
        }

        private string ShowInputDialog(string title, string promptText, string defaultVal = "")
        {
            Form prompt = new Form() { Width = 400, Height = 160, FormBorderStyle = FormBorderStyle.FixedDialog, Text = title, StartPosition = FormStartPosition.CenterScreen };
            Label lbl = new Label() { Left = 20, Top = 15, Text = promptText, Width = 350 };
            TextBox textBox = new TextBox() { Left = 20, Top = 45, Width = 340, Text = defaultVal };
            Button confirm = new Button() { Text = "ОК", Left = 280, Width = 80, Top = 85, DialogResult = DialogResult.OK };
            prompt.Controls.Add(textBox); prompt.Controls.Add(confirm); prompt.Controls.Add(lbl);
            prompt.AcceptButton = confirm;
            return prompt.ShowDialog() == DialogResult.OK ? textBox.Text : "";
        }
    }
}