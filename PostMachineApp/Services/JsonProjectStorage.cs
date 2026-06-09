using System;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace PostMachineApp.Services
{
    public class JsonProjectStorage : IProjectStorage
    {
        private readonly JsonSerializerOptions options;

        public JsonProjectStorage()
        {
            options = CreateOptions();
        }

        public void Save(string path, PostMachineProject project)
        {
            if (string.IsNullOrWhiteSpace(path))
                throw new ArgumentException("Путь к файлу не может быть пустым.", nameof(path));

            if (project == null)
                throw new ArgumentNullException(nameof(project));

            string json = JsonSerializer.Serialize(project, options);
            File.WriteAllText(path, json);
        }

        public PostMachineProject Load(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
                throw new ArgumentException("Путь к файлу не может быть пустым.", nameof(path));

            if (!File.Exists(path))
                throw new FileNotFoundException("Файл задачи не найден.", path);

            string json = File.ReadAllText(path);

            PostMachineProject? project = JsonSerializer.Deserialize<PostMachineProject>(json, options);

            if (project == null)
                throw new InvalidOperationException("Не удалось загрузить файл задачи.");

            return project;
        }

        private JsonSerializerOptions CreateOptions()
        {
            JsonSerializerOptions serializerOptions = new JsonSerializerOptions
            {
                WriteIndented = true
            };

            serializerOptions.Converters.Add(new JsonStringEnumConverter());

            return serializerOptions;
        }
    }
}