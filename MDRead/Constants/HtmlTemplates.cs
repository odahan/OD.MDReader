using System.Text.Json;

namespace MDRead.Constants;

/// <summary>
/// Provides HTML tags, replacement templates, scripts, and styles.
/// </summary>
internal static class HtmlTemplates
{
    /// <summary>Gets the empty HTML base tag.</summary>
    public const string BaseTagFormat = "<base href=\"{0}\">";

    /// <summary>
    /// Gets the script that scrolls fragment links within the rendered document.
    /// </summary>
    public const string InternalAnchorScript =
        "<script>window.mdreadScrollToAnchor=function(id){" +
        "try{id=decodeURIComponent(id);}catch(_){}" +
        "if(!id){window.scrollTo(0,0);return;}" +
        "var t=document.getElementById(id);if(t)t.scrollIntoView();};" +
        "document.addEventListener('click',function(e){" +
        "var a=e.target.closest('a');if(!a)return;" +
        "var h=a.getAttribute('href');if(!h||h.charAt(0)!=='#')return;" +
        "e.preventDefault();window.mdreadScrollToAnchor(h.slice(1));},true);</script>";

    /// <summary>Creates the script that scrolls to a linked anchor after the preview loads.</summary>
    public static string CreateInitialAnchorScript(string fragment) =>
        "<script>window.addEventListener('load',function(){window.mdreadScrollToAnchor(" +
        JsonSerializer.Serialize(fragment[1..]) + ");},{once:true});</script>";

    /// <summary>
    /// Gets the script that forwards preview links, preserving slash-prefixed drive references.
    /// </summary>
    public const string ClickInterceptionScript =
        "<script>document.addEventListener('click',function(e){" +
        "var a=e.target.closest('a');if(!a)return;" +
        "var h=a.getAttribute('href');if(!h)return;" +
        "if(h.charAt(0)==='#')return;" +
        "var target=h&&/^\\/[A-Za-z]:\\//.test(h)?h:a.href;" +
        "if(target){e.preventDefault();" +
        "window.chrome.webview.postMessage(target);}},true);</script>";

    /// <summary>
    /// Gets the script that forwards preview keyboard shortcuts to the WPF host.
    /// </summary>
    public const string KeyboardInterceptionScript =
        "<script>document.addEventListener('keydown',function(e){var c=null;" +
        "if(e.key==='Escape'&&!e.ctrlKey&&!e.altKey&&!e.shiftKey){c='exit';}" +
        "else if(e.ctrlKey&&!e.altKey){var k=e.key.toLowerCase();" +
        "if(!e.shiftKey&&k==='s'){c='save';}" +
        "else if(!e.shiftKey&&k==='o'){c='open';}" +
        "else if(!e.shiftKey&&k==='n'){c='new';}" +
        "else if(e.shiftKey&&k==='s'){c='save-as';}}" +
        "else if(e.altKey&&!e.ctrlKey&&!e.shiftKey&&e.key==='ArrowLeft'){c='back';}" +
        "if(c){e.preventDefault();window.chrome.webview.postMessage(" +
        "'mdread-command:'+c);}},true);</script>";

    /// <summary>
    /// Creates a script that reloads relative image resources without using a cached response.
    /// </summary>
    /// <param name="resourceVersion">The version appended to image URLs.</param>
    /// <returns>A script that refreshes relative image resources.</returns>
    public static string CreateResourceReloadScript(long resourceVersion) =>
        $"<script>document.querySelectorAll('img[src]').forEach(function(i){{" +
        "var s=i.getAttribute('src');" +
        "if(!s||/^(?:[a-z][a-z0-9+.-]*:|\\/\\/)/i.test(s))return;" +
        "var h=s.indexOf('#'),f=h<0?'':s.slice(h),p=h<0?s:s.slice(0,h);" +
        $"i.setAttribute('src',p+(p.indexOf('?')<0?'?':'&')+'_mdreadReload={resourceVersion}'+f);" +
        "});</script>";

    /// <summary>Gets styles shared by light and dark preview themes.</summary>
    public const string BaseStyles =
        "body{font-family:Segoe UI,Arial,sans-serif;line-height:1.6;" +
        "max-width:960px;margin:0 auto;padding:32px}" +
        "h1,h2,h3,h4,h5,h6{line-height:1.25}" +
        "pre{padding:14px;overflow:auto;border-radius:6px}" +
        "code{font-family:Consolas,monospace;padding:2px 4px;border-radius:3px}" +
        "pre code{padding:0}" +
        "blockquote{margin-left:0;padding-left:16px;border-left:4px solid}" +
        "table{border-collapse:collapse;max-width:100%}" +
        "th,td{padding:8px 12px;border:1px solid}th{text-align:left}" +
        ".task-list-item{list-style:none}" +
        ".task-list-item input{margin:0 7px 0 -20px}" +
        ".footnotes{margin-top:32px;font-size:.9em}" +
        "img{max-width:100%}";

    /// <summary>Gets the dark preview-theme styles.</summary>
    public const string DarkStyles =
        "body{background:#1e1e1e;color:#e8e8e8}" +
        "a{color:#72b7ff}" +
        "pre,code{background:#2b2b2b}" +
        "blockquote{border-color:#777;color:#ccc}" +
        "th,td{border-color:#555}th{background:#2b2b2b}" +
        "html,body{scrollbar-face-color:#525252;scrollbar-track-color:#1e1e1e;" +
        "scrollbar-arrow-color:#d8d8d8;scrollbar-shadow-color:#1e1e1e;" +
        "scrollbar-highlight-color:#525252;scrollbar-3dlight-color:#1e1e1e;" +
        "scrollbar-darkshadow-color:#1e1e1e;scrollbar-base-color:#303030}" +
        "@supports not selector(::-webkit-scrollbar){" +
        "html,body{scrollbar-color:#525252 #1e1e1e}}" +
        "::-webkit-scrollbar{width:12px;height:12px}" +
        "::-webkit-scrollbar-track{background:transparent}" +
        "::-webkit-scrollbar-thumb{background:#525252;border-radius:6px}" +
        "::-webkit-scrollbar-thumb:hover{background:#6b6b6b}" +
        "::-webkit-scrollbar-corner{background:#1e1e1e}";

    /// <summary>Gets the light preview-theme styles.</summary>
    public const string LightStyles =
        "body{background:#fff;color:#15171a}" +
        "a{color:#0645ad}" +
        "pre,code{background:#e9edf2}" +
        "blockquote{border-color:#8793a1;color:#374151}" +
        "th,td{border-color:#cbd5e1}th{background:#f2f4f7}" +
        "html,body{scrollbar-face-color:#a7b1bd;scrollbar-track-color:#f2f4f7;" +
        "scrollbar-arrow-color:#253143;scrollbar-shadow-color:#f2f4f7;" +
        "scrollbar-highlight-color:#c5cdd6;scrollbar-3dlight-color:#f2f4f7;" +
        "scrollbar-darkshadow-color:#d7dce3;scrollbar-base-color:#d7dce3}" +
        "@supports not selector(::-webkit-scrollbar){" +
        "html,body{scrollbar-color:#a7b1bd #f2f4f7}}" +
        "::-webkit-scrollbar{width:12px;height:12px}" +
        "::-webkit-scrollbar-track{background:transparent}" +
        "::-webkit-scrollbar-thumb{background:#a7b1bd;border-radius:6px}" +
        "::-webkit-scrollbar-thumb:hover{background:#8d99a7}" +
        "::-webkit-scrollbar-corner{background:#f2f4f7}";

    /// <summary>
    /// Builds a complete standalone HTML document.
    /// </summary>
    /// <param name="baseTag">The optional encoded base tag.</param>
    /// <param name="title">The encoded document title.</param>
    /// <param name="themeStyles">The current theme style sheet.</param>
    /// <param name="body">The converted Markdown body.</param>
    /// <param name="script">The optional host-integration script.</param>
    /// <returns>The standalone HTML document.</returns>
    public static string BuildDocument(
        string baseTag,
        string title,
        string themeStyles,
        string body,
        string script) =>
        $"""
         <!doctype html>
         <html lang="en">
         <head>
         <meta charset="utf-8">
         {baseTag}
         <meta name="viewport" content="width=device-width,initial-scale=1">
         <title>{title}</title>
         <style>{BaseStyles}{themeStyles}</style>
         </head>
         <body>{body}{script}</body>
         </html>
         """;
}
