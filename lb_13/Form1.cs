namespace Lb_13
{
    using System.Runtime.InteropServices;
    using Word = Microsoft.Office.Interop.Word;

    public partial class Form1 : Form
    {
        // Роздільник частин заголовка: "ПІП,  Група,  Семестр".
        private const string TitleSeparator = ",  ";

        public Form1()
        {
            InitializeComponent();
            UiTheme.Theme.Apply(this);
            openFileDialog1.Filter = "Документи Word (*.docx;*.doc)|*.docx;*.doc|Усі файли (*.*)|*.*";
        }

        private static void ShowWordError(string action, Exception ex) =>
            MessageBox.Show($"{action}:\n{ex.Message}\n\nПотрібен встановлений Microsoft Word.", "Word",
                MessageBoxButtons.OK, MessageBoxIcon.Error);

        // Open — новий документ Word із заголовком і таблицею.
        private void button1_Click(object sender, EventArgs e)
        {
            var dataRows = dataGridView1.Rows.Cast<DataGridViewRow>().Where(r => !r.IsNewRow).ToList();
            int colCount = dataGridView1.ColumnCount;

            try
            {
                var word = new Word.Application { Visible = true };
                Word.Document doc = word.Documents.Add();

                // Заголовок: жирний, по центру.
                Word.Paragraph title = doc.Paragraphs[1];
                title.Range.Text = string.Join(TitleSeparator, textBox1.Text, comboBox1.Text, comboBox2.Text);
                title.Range.Bold = 1;
                title.Range.Font.Name = "Times New Roman";
                title.Range.Font.Size = 16;
                title.Alignment = Word.WdParagraphAlignment.wdAlignParagraphCenter;
                title.Range.InsertParagraphAfter();

                // Таблиця: рядок заголовків + рядки даних. Клітинки заповнюються
                // напряму — раніше порожня клітинка зсувала всі наступні значення.
                Word.Range tableRange = doc.Paragraphs[doc.Paragraphs.Count].Range;
                tableRange.Bold = 0;
                tableRange.Font.Size = 12;
                tableRange.ParagraphFormat.Alignment = Word.WdParagraphAlignment.wdAlignParagraphLeft;

                Word.Table table = doc.Tables.Add(tableRange, dataRows.Count + 1, colCount);
                table.Borders.Enable = 1;
                for (int col = 0; col < colCount; col++)
                    table.Cell(1, col + 1).Range.Text = dataGridView1.Columns[col].HeaderText;

                for (int row = 0; row < dataRows.Count; row++)
                    for (int col = 0; col < colCount; col++)
                        table.Cell(row + 2, col + 1).Range.Text = dataRows[row].Cells[col].Value?.ToString() ?? "";
            }
            catch (COMException ex)
            {
                ShowWordError("Не вдалося створити документ Word", ex);
            }
        }

        // Load — читає заголовок і таблицю з раніше збереженого документа.
        private void button2_Click(object sender, EventArgs e)
        {
            if (openFileDialog1.ShowDialog() != DialogResult.OK) return;

            Word.Application? word = null;
            Word.Document? doc = null;
            try
            {
                word = new Word.Application();
                doc = word.Documents.Open(openFileDialog1.FileName, ReadOnly: true);

                string titleText = doc.Paragraphs[1].Range.Text.Trim();
                string[] parts = titleText.Split(new[] { TitleSeparator }, StringSplitOptions.None);
                textBox1.Text = parts.Length > 0 ? parts[0] : "";
                comboBox1.Text = parts.Length > 1 ? parts[1] : "";
                comboBox2.Text = parts.Length > 2 ? parts[2] : "";

                if (doc.Tables.Count == 0)
                {
                    MessageBox.Show("У документі немає таблиці.", "Word", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                Word.Table table = doc.Tables[1];
                int colCount = Math.Min(table.Columns.Count, dataGridView1.ColumnCount);

                dataGridView1.Rows.Clear();
                for (int row = 2; row <= table.Rows.Count; row++) // рядок 1 — заголовки
                {
                    int index = dataGridView1.Rows.Add();
                    for (int col = 1; col <= colCount; col++)
                        dataGridView1.Rows[index].Cells[col - 1].Value = table.Cell(row, col).Range.Text.TrimEnd('\r', '\a');
                }
            }
            catch (COMException ex)
            {
                ShowWordError("Не вдалося прочитати документ Word", ex);
            }
            finally
            {
                // Раніше Quit() викликався навіть після "Скасувати" (падіння на null)
                // і закривав Word з документом, створеним кнопкою Open.
                doc?.Close(false);
                word?.Quit(false);
                if (doc != null) Marshal.ReleaseComObject(doc);
                if (word != null) Marshal.ReleaseComObject(word);
            }
        }
    }
}
