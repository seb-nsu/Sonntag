using System;
using Godot;

namespace Sonntag;

/// <summary>Knopf der Leiste: gezeichnetes Zeichen über dem Wort.</summary>
public partial class BarButton : Button
{
    private string _sign = "";

    public string Sign
    {
        get => _sign;
        set
        {
            _sign = value;
            QueueRedraw();
        }
    }

    public static BarButton Create(string sign, Action pressed)
    {
        var button = new BarButton { Sign = sign, ThemeTypeVariation = Style.Bar, CustomMinimumSize = new Vector2(122, 62) };
        button.Pressed += pressed;
        return button;
    }

    public override void _Draw()
    {
        DrawSetTransform(new Vector2(Size.X / 2, 20));
        var color = Style.Brass;
        void Line(float x1, float y1, float x2, float y2, float width = 2) => DrawLine(new(x1, y1), new(x2, y2), color, width, true);
        void Triangle(float x) => DrawColoredPolygon([new(x, -8), new(x + 11, 0), new(x, 8)], color);
        switch (_sign)
        {
            case "pause":
                DrawRect(new Rect2(-7, -8, 5, 16), color);
                DrawRect(new Rect2(2, -8, 5, 16), color);
                break;
            case "laufen":
                Triangle(-4);
                break;
            case "vorspulen":
                Triangle(-11);
                Triangle(0);
                break;
            case "telefon":
                DrawArc(new Vector2(0, 3), 10, Mathf.Pi, Mathf.Tau, 20, color, 4, true);
                DrawRect(new Rect2(-13, 1, 7, 6), color);
                DrawRect(new Rect2(6, 1, 7, 6), color);
                break;
            case "kartei":
                DrawRect(new Rect2(-11, -2, 22, 10), color, false, 2);
                Line(-8, -5, 8, -5);
                Line(-5, -8, 5, -8);
                Line(-3, 3, 3, 3);
                break;
            case "notizbuch":
                DrawRect(new Rect2(-8, -9, 16, 18), color, false, 2);
                Line(-4, -9, -4, 9);
                Line(-1, -4, 5, -4);
                Line(-1, 0, 5, 0);
                break;
            case "zeitleiste":
                Line(-13, 0, 13, 0);
                foreach (var x in new[] { -9, 0, 9 })
                {
                    DrawCircle(new Vector2(x, 0), 4, color);
                }

                break;
            default:
                Line(-9, -6, 9, -6);
                Line(-9, 0, 9, 0);
                Line(-9, 6, 9, 6);
                break;
        }
    }
}
