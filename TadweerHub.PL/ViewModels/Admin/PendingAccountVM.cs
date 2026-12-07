namespace TadweerHub.PL.ViewModels.Admin;

public class DocumentItemVM
{
    public string DocType { get; set; } = "";
    public string FileUrl { get; set; } = "";
}
public class PendingAccountVM
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Role { get; set; } = "factory";
    public string Governorate { get; set; } = "";
    public List<DocumentItemVM> Documents { get; set; } = new();
    public string? MissingDocument { get; set; }
    public DateTime SubmittedAt { get; set; }
}
