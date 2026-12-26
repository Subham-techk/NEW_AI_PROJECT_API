using Business_Layer.Common;

namespace Business_Layer.Masters;

public class Material : ErpRecord
{
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public string Hsn { get; set; } = "";
    public string Packing { get; set; } = "";
    public string Handling { get; set; } = "";
    public string Status { get; set; } = "";
}
