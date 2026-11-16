using System;
using System.IO;
using OC2ModSettings;
using UnityEngine;

public sealed partial class ModSettingsUnityTests
{
    private static Rect BoundsIn(RectTransform item, Transform space)
    {
        Vector3[] corners = new Vector3[4]; item.GetWorldCorners(corners);
        Vector3 min = space.InverseTransformPoint(corners[0]), max = min;
        foreach (Vector3 point in corners)
        { Vector3 local = space.InverseTransformPoint(point); min = Vector3.Min(min, local); max = Vector3.Max(max, local); }
        return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
    }
    private void VerifyLayout(NativePage page)
    {
        Transform body = page.transform.Find("SettingsBody");
        RectTransform backer = body.Find("HeaderBacker") as RectTransform;
        RectTransform title = backer.Find("Header") as RectTransform;
        Rect titleBounds = BoundsIn(title, backer);
        Check(Mathf.Abs(titleBounds.center.x - backer.rect.center.x) < 1, "main title centered within native blue banner");
        Rect banner = BoundsIn(backer, body);
        Rect subtitle = BoundsIn(body.Find("CurrentMod") as RectTransform, body);
        Rect right = BoundsIn(page.Right.Viewport, body);
        Rect left = BoundsIn(page.Left.Viewport, body);
        Rect close = BoundsIn(body.Find("CloseModSettings") as RectTransform, body);
        Rect help = BoundsIn(body.Find("Explanation") as RectTransform, body);
        Check(subtitle.xMin - banner.xMax >= 8, "MOD subtitle sits beside blue banner with eight UI units clearance");
        Check(subtitle.yMin - right.yMax >= 8, "MOD subtitle clears search viewport by at least eight UI units");
        Check(banner.yMin - left.yMax >= 8 && banner.yMin - left.yMax <= 24, "settings viewport uses space directly below native banner");
        Check(Mathf.Abs(left.yMax - right.yMax) < 1 && Mathf.Abs(left.yMin - right.yMin) < 1, "independent column viewports share top and bottom edges");
        Rect frame = ((RectTransform)body).rect;
        Check(close.yMin >= frame.yMin + frame.height * .10f && close.yMax < right.yMin - 8 && close.xMin > help.xMax, "close and help remain inside visible native footer without overlap");
        Check(help.xMin >= frame.xMin + frame.width * .20f && close.xMin - help.xMax >= 16
            && help.yMax < right.yMin - 8, "footer hint clears native lower notch and close button");
        File.WriteAllText(Path.Combine(output, "layout-checks.txt"), "Banner=" + banner + "\nTitleCenterDelta=" + (titleBounds.center.x - backer.rect.center.x)
            + "\nFrame=" + frame + "\nSubtitle=" + subtitle + "\nBannerGap=" + (subtitle.xMin - banner.xMax) + "\nSearchGap=" + (subtitle.yMin - right.yMax)
            + "\nLeft=" + left + "\nRight=" + right + "\nClose=" + close + "\nHelp=" + help);
    }
}
