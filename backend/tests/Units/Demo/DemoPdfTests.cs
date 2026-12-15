using FluentAssertions;
using MyUAAcademiaB.Demo;
using System.Text;

namespace units
{
    public class DemoPdfTests
    {
        // La table des positions doit pointer sur les bons octets, sinon certains lecteurs refusent le fichier
        [Fact]
        public void Create_WritesAPdfWhoseCrossReferencesPointAtItsObjects()
        {
            var pdf = DemoPdf.Create("Pièce d'identité", "Alice (DEMO-APP-001)");
            var text = Encoding.Latin1.GetString(pdf);

            text.Should().StartWith("%PDF-1.4").And.EndWith("%%EOF\n");
            var xref = int.Parse(text.Split("startxref\n")[1].Split('\n')[0]);
            text[xref..].Should().StartWith("xref");

            var entries = text[xref..].Split('\n').Skip(3).Take(5).ToList();
            for (var i = 0; i < entries.Count; i++)
                text[int.Parse(entries[i][..10])..].Should().StartWith($"{i + 1} 0 obj");

            text.Should().Contain("(Pièce d'identité) Tj", because: "les accents passent en WinAnsi, un octet chacun");
        }
    }
}
