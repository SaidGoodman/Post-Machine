using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PostMachineApp.Services
{
    public class ValidationResult
    {
        public bool IsValid => Errors.Count == 0;

        public List<string> Errors { get; } = new();

        public void AddError(string error)
        {
            Errors.Add(error);
        }

        public string GetMessage()
        {
            if (IsValid)
                return "Ошибок не найдено.";

            return string.Join(Environment.NewLine, Errors);
        }
    }
}