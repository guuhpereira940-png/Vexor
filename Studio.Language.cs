namespace Vexor;
sealed partial class Studio
{
    static bool English;
    static string T(string pt,string en)=>English?en:pt;
    void LoadLanguage()
    {
        try{var file=Path.Combine(state,"language.txt");English=File.Exists(file)?File.ReadAllText(file).Trim()=="en":!System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName.Equals("pt",StringComparison.OrdinalIgnoreCase);}catch{}
    }
    Control LanguageRow()
    {
        var choice=new GlassSelect();choice.SetChoices(new[]{"Português (Brasil)","English"});choice.SelectedIndex=English?1:0;
        choice.SelectedIndexChanged+=(_,_)=>{Directory.CreateDirectory(state);File.WriteAllText(Path.Combine(state,"language.txt"),choice.SelectedIndex==1?"en":"pt-BR");MessageBox.Show(this,T("Reabra o VEXOR para aplicar o idioma.","Reopen VEXOR to apply the language."));};
        return SettingRow(T("Idioma","Language"),T("Aplicado ao reabrir o VEXOR.","Applied when VEXOR is reopened."),choice);
    }
}
