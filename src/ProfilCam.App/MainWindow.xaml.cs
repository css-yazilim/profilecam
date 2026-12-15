using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using ProfilCam.Core.Generation;
using ProfilCam.Core.Model;
using ProfilCam.Core.Samples;
using ProfilCam.Core.Serialization;
using ProfilCam.Interchange;

namespace ProfilCam.App;

/// <summary>
/// İlk adım kabuğu: proje açma/kaydetme, işlem ağacı, doğrulama sonuçları ve ara format dışa aktarımı.
/// 3D görünüm, işlem düzenleme, mengene yerleşimi ve simülasyon sonraki adımlarda gelecek.
/// </summary>
public partial class MainWindow : Window
{
    private Project? _project;

    public MainWindow()
    {
        InitializeComponent();
        LoadProject(SampleProjects.OrnekGarnet(), "Örnek proje");
    }

    private void LoadProject(Project project, string source)
    {
        _project = project;
        BuildTree(project);
        var issues = ProjectValidator.Validate(project);
        IssuesBox.Text = issues.Count == 0 ? "Proje geçerli." : string.Join(Environment.NewLine, issues);
        StatusText.Text = $"{source} yüklendi · {project.Machine.Name}";
    }

    private void BuildTree(Project project)
    {
        OperationTree.Items.Clear();
        var job = new TreeViewItem { Header = $"İş {project.Job.No}: {project.Job.Name}", IsExpanded = true };
        for (var bi = 0; bi < project.Job.Bars.Count; bi++)
        {
            var bar = project.Job.Bars[bi];
            var profile = project.FindProfile(bar.ProfileId);
            var barItem = new TreeViewItem
            {
                Header = $"Bar {bi + 1}: {profile?.Name ?? bar.ProfileId} · {F(bar.Length)} mm",
                IsExpanded = true,
            };

            var clamps = new TreeViewItem { Header = $"Mengeneler ({bar.Clamps.Count})" };
            foreach (var c in bar.Clamps) clamps.Items.Add($"Mengene {c.No} · X {F(c.X)}");
            barItem.Items.Add(clamps);

            foreach (var part in bar.Parts)
            {
                var partItem = new TreeViewItem { Header = $"Parça {part.No}: {part.Name} · {F(part.Length)} mm", IsExpanded = true };
                foreach (var group in part.Operations.GroupBy(o => o.ToolNo))
                {
                    var tool = project.Machine.FindTool(group.Key);
                    var toolItem = new TreeViewItem { Header = $"T{group.Key} {tool?.Name}", IsExpanded = true };
                    foreach (var op in group) toolItem.Items.Add($"{op.Id} · {op.Name} · {op.Face}");
                    partItem.Items.Add(toolItem);
                }
                barItem.Items.Add(partItem);
            }
            job.Items.Add(barItem);
        }
        OperationTree.Items.Add(job);
    }

    private static string F(double v) => v.ToString("0.###", CultureInfo.CurrentCulture);

    private void OpenSample_Click(object sender, RoutedEventArgs e) => LoadProject(SampleProjects.OrnekGarnet(), "Örnek proje");

    private void Open_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new OpenFileDialog { Filter = "ProfilCAM projesi (*.pcam.json)|*.pcam.json|Tüm dosyalar|*.*" };
        if (dlg.ShowDialog(this) != true) return;
        try
        {
            LoadProject(ProjectSerializer.Load(dlg.FileName), Path.GetFileName(dlg.FileName));
        }
        catch (Exception ex) when (ex is ProjectFormatException or IOException)
        {
            MessageBox.Show(this, ex.Message, "Proje açılamadı", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        if (_project is null) return;
        var dlg = new SaveFileDialog { Filter = "ProfilCAM projesi (*.pcam.json)|*.pcam.json", FileName = "proje.pcam.json" };
        if (dlg.ShowDialog(this) != true) return;
        ProjectSerializer.Save(_project, dlg.FileName);
        StatusText.Text = $"Kaydedildi: {dlg.FileName}";
    }

    private void Export_Click(object sender, RoutedEventArgs e)
    {
        if (_project is null) return;
        InterchangeDocument doc;
        try
        {
            doc = ProgramGenerator.Generate(_project);
        }
        catch (ProjectInvalidException ex)
        {
            IssuesBox.Text = string.Join(Environment.NewLine, ex.Issues);
            MessageBox.Show(this, "Projede hatalar var; ayrıntılar alttaki listede.", "Dışa aktarılamadı",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var dlg = new SaveFileDialog { Filter = "ProfilCAM ara format (*.pcev.json)|*.pcev.json", FileName = "program.pcev.json" };
        if (dlg.ShowDialog(this) != true) return;
        using (var fs = File.Create(dlg.FileName)) EventStreamSerializer.Write(doc, fs);
        StatusText.Text = $"Ara format v{doc.Version} yazıldı: {dlg.FileName} ({doc.Events.Count} olay)";
    }

    private void Exit_Click(object sender, RoutedEventArgs e) => Close();
}
