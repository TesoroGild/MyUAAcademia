using System.Text;

namespace MyUAAcademiaB.Demo
{
    // Un PDF d'une page, écrit à la main : les pièces des dossiers démo, sans dépendance de plus
    public static class DemoPdf
    {
        // Latin-1 : mêmes codes que WinAnsiEncoding pour les lettres accentuées du français
        private static readonly Encoding Latin1 = Encoding.Latin1;

        public static byte[] Create(params string[] lines)
        {
            var text = new StringBuilder("BT /F1 14 Tf 72 760 Td 18 TL\n");
            foreach (var line in lines)
                text.Append('(').Append(Escape(line)).Append(") Tj T*\n");
            text.Append("ET");
            var stream = text.ToString();

            var objects = new[]
            {
                "<< /Type /Catalog /Pages 2 0 R >>",
                "<< /Type /Pages /Kids [3 0 R] /Count 1 >>",
                "<< /Type /Page /Parent 2 0 R /MediaBox [0 0 612 792] /Contents 4 0 R /Resources << /Font << /F1 5 0 R >> >> >>",
                $"<< /Length {Latin1.GetByteCount(stream)} >>\nstream\n{stream}\nendstream",
                "<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica /Encoding /WinAnsiEncoding >>"
            };

            using var pdf = new MemoryStream();
            void Write(string s) { var bytes = Latin1.GetBytes(s); pdf.Write(bytes, 0, bytes.Length); }

            Write("%PDF-1.4\n");
            var offsets = new long[objects.Length];
            for (var i = 0; i < objects.Length; i++)
            {
                offsets[i] = pdf.Position;
                Write($"{i + 1} 0 obj\n{objects[i]}\nendobj\n");
            }

            // La table des positions : chaque entrée fait exactement 20 octets
            var xref = pdf.Position;
            Write($"xref\n0 {objects.Length + 1}\n0000000000 65535 f \n");
            foreach (var offset in offsets) Write($"{offset:D10} 00000 n \n");
            Write($"trailer\n<< /Size {objects.Length + 1} /Root 1 0 R >>\nstartxref\n{xref}\n%%EOF\n");

            return pdf.ToArray();
        }

        private static string Escape(string s) => s.Replace("\\", "\\\\").Replace("(", "\\(").Replace(")", "\\)");
    }
}
