using Microsoft.EntityFrameworkCore.Metadata.Internal;

namespace WebApplication1
{
    public class Request
    {
        public int Id { get; set; }
        public string Description { get; set; } = "";
        public int IdDepartment { get; set; }
    }
}
