namespace PostMachineApp.Services
{
    public interface IProjectStorage
    {
        void Save(string path, PostMachineProject project);

        PostMachineProject Load(string path);
    }
}