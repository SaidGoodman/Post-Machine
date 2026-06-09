using System;
using System.IO;
using System.Windows.Forms;

namespace PostMachineApp.Services
{
    public class HelpService
    {
        private readonly string helpFolderName;

        private readonly string helpFileName;

        public HelpService()
        {
            helpFolderName = "Help";
            helpFileName = "PostMachineHelp.chm";
        }

        public string GetHelpFilePath()
        {
            return Path.Combine(
                AppDomain.CurrentDomain.BaseDirectory,
                helpFolderName,
                helpFileName
            );
        }

        public void OpenHelp(Control owner, string topic)
        {
            string path = GetHelpFilePath();

            if (!File.Exists(path))
            {
                MessageBox.Show(
                    "Файл справки не найден: " + path,
                    "Ошибка справочной системы"
                );

                return;
            }

            Help.ShowHelp(owner, path, HelpNavigator.Topic, topic);
        }
    }
}