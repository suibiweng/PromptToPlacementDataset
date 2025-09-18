using System.Text;

public static class LlmPromptBuilder
{
    public static string BuildParaphrasePrompt(string jsonRecord, int N = 6)
    {
        var sb = new StringBuilder();
        sb.AppendLine("You will rephrase spatial facts without changing them.");
        sb.AppendLine();
        sb.AppendLine("RULES:\n- Keep exactly the same relations and object names.\n- Do not add/remove/contradict relations.\n- Do not invent objects or numbers.\n- Return JSON: {\"paraphrases\": [\"...\", \"...\"]} with N variants.");
        sb.AppendLine();
        sb.AppendLine("Allowed synonym map (examples):\nleft_of → to the left of | on the left side of\nright_of → to the right of | on the right side of\nin_front_of → in front of | toward the front of\nbehind → behind | toward the back of\nadjacent_to → adjacent to | touching\nvery_close_to → very close to | immediately next to\nnear → near | close to\nfar_from → far from | well away from\nslightly_* → slightly <base>\nfar_* → far <base>\nbetween:A|B → between A and B\nclosest_to:X → closest to X | nearest to X\nedge/corner tokens map to phrases like: near the front edge, near the back-right corner.");
        sb.AppendLine();
        sb.AppendLine($"N = {N}");
        sb.AppendLine("Record:\n" + jsonRecord);
        return sb.ToString();
    }
}
