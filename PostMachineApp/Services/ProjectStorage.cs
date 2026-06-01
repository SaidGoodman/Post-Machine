using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using System.Text.Json;
using System.Text.Json.Serialization;

namespace PostMachineApp.Services
{
    public static class ProjectStorage
    {
        private static readonly JsonSerializerOptions Options = CreateOptions();

        public static void Save(string path, PostMachineProject project)
        {
            string json = JsonSerializer.Serialize(project, Options);
            File.WriteAllText(path, json);
        }

        public static PostMachineProject Load(string path)
        {
            string json = File.ReadAllText(path);

            PostMachineProject? project = JsonSerializer.Deserialize<PostMachineProject>(json, Options);

            if (project == null)
                throw new InvalidOperationException("Не удалось загрузить файл задачи.");

            return project;
        }

        private static JsonSerializerOptions CreateOptions()
        {
            JsonSerializerOptions options = new JsonSerializerOptions
            {
                WriteIndented = true
            };

            options.Converters.Add(new JsonStringEnumConverter());

            return options;
        }
    }
}
