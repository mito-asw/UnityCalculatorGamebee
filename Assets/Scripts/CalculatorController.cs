using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using TMPro;
using UnityEngine;

public class CalculatorController : MonoBehaviour
{
    [Header("UI References")]
    public TextMeshProUGUI expressionText;   
    public TextMeshProUGUI resultText;       

    private StringBuilder _exprBuilder = new StringBuilder();

    public static CalculatorController Instance { get; private set; }

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    private void Start()
    {
        RefreshUI();
    }

    public void OnInputPress(string value)
    {
        if (_exprBuilder.Length > 200) return;

        _exprBuilder.Append(value);
        RefreshUI();
    }

    public void OnClearExpression()
    {
        _exprBuilder.Clear();
        RefreshUI();
    }

    public void OnResetAll()
    {
        _exprBuilder.Clear();
        resultText.text = "";
        RefreshUI();
    }

    public void OnBackspace()
    {
        if (_exprBuilder.Length > 0) _exprBuilder.Remove(_exprBuilder.Length - 1, 1);
        RefreshUI();
    }

    public void OnEvaluate()
    {
        string expr = _exprBuilder.ToString();
        if (string.IsNullOrWhiteSpace(expr)) return;

        try
        {
            double value = EvaluateExpression(expr);
            resultText.text = FormatDouble(value);
        }
        catch (Exception ex)
        {
            resultText.text = $"Error: {ex.Message}";
        }
    }


    private void RefreshUI()
    {
        expressionText.text = _exprBuilder.Length > 0 ? _exprBuilder.ToString() : "0";
    }

    private double EvaluateExpression(string expression)
    {
        var tokens = Tokenize(expression);
        var postfix = InfixToPostfix(tokens);
        return EvaluatePostfix(postfix);
    }

    private enum TokenType { Number, Operator, LeftParen, RightParen }

    private struct Token
    {
        public TokenType Type;
        public string Text;
    }

    private static List<Token> Tokenize(string s)
    {
        List<Token> tokens = new List<Token>();
        int i = 0;
        while (i < s.Length)
        {
            char c = s[i];
            if (char.IsWhiteSpace(c)) { i++; continue; }

            if (char.IsDigit(c) || c == '.')
            {
                int start = i;
                bool seenDot = (c == '.');
                i++;
                while (i < s.Length && (char.IsDigit(s[i]) || (!seenDot && s[i] == '.')))
                {
                    if (s[i] == '.') seenDot = true;
                    i++;
                }
                tokens.Add(new Token { Type = TokenType.Number, Text = s.Substring(start, i - start) });
                continue;
            }

            if (c == '-' && (tokens.Count == 0 ||
                tokens[tokens.Count - 1].Type == TokenType.Operator ||
                tokens[tokens.Count - 1].Type == TokenType.LeftParen))
            {
                int start = i;
                i++;
                if (i < s.Length && (char.IsDigit(s[i]) || s[i] == '.'))
                {
                    bool seenDot = false;
                    while (i < s.Length && (char.IsDigit(s[i]) || (!seenDot && s[i] == '.')))
                    {
                        if (s[i] == '.') seenDot = true;
                        i++;
                    }
                    tokens.Add(new Token { Type = TokenType.Number, Text = s.Substring(start, i - start) });
                    continue;
                }
                else
                {
                    tokens.Add(new Token { Type = TokenType.Operator, Text = "-" });
                    continue;
                }
            }

            if (c == '+' || c == '-' || c == '*' || c == '/')
            {
                tokens.Add(new Token { Type = TokenType.Operator, Text = c.ToString() });
                i++;
                continue;
            }

            if (c == '(')
            {
                tokens.Add(new Token { Type = TokenType.LeftParen, Text = "(" });
                i++;
                continue;
            }
            if (c == ')')
            {
                tokens.Add(new Token { Type = TokenType.RightParen, Text = ")" });
                i++;
                continue;
            }

            throw new Exception($"Invalid character '{c}'");
        }

        return tokens;
    }

    private static int Precedence(string op)
    {
        if (op == "+" || op == "-") return 1;
        if (op == "*" || op == "/") return 2;
        return 0;
    }

    private static bool IsLeftAssociative(string op)
    {
        return true;
    }

    private static List<Token> InfixToPostfix(List<Token> tokens)
    {
        List<Token> output = new List<Token>();
        Stack<Token> operators = new Stack<Token>();

        foreach (var token in tokens)
        {
            if (token.Type == TokenType.Number)
            {
                output.Add(token);
            }
            else if (token.Type == TokenType.Operator)
            {
                while (operators.Count > 0)
                {
                    var top = operators.Peek();
                    if (top.Type == TokenType.Operator &&
                        ((IsLeftAssociative(token.Text) && Precedence(token.Text) <= Precedence(top.Text))
                         || (!IsLeftAssociative(token.Text) && Precedence(token.Text) < Precedence(top.Text))))
                    {
                        output.Add(operators.Pop());
                    }
                    else break;
                }
                operators.Push(token);
            }
            else if (token.Type == TokenType.LeftParen)
            {
                operators.Push(token);
            }
            else if (token.Type == TokenType.RightParen)
            {
                bool foundLeft = false;
                while (operators.Count > 0)
                {
                    var top = operators.Pop();
                    if (top.Type == TokenType.LeftParen) { foundLeft = true; break; }
                    else output.Add(top);
                }
                if (!foundLeft) throw new Exception("Mismatched parentheses");
            }
        }

        while (operators.Count > 0)
        {
            var top = operators.Pop();
            if (top.Type == TokenType.LeftParen || top.Type == TokenType.RightParen)
                throw new Exception("Mismatched parentheses");
            output.Add(top);
        }

        return output;
    }

    private static double EvaluatePostfix(List<Token> postfix)
    {
        Stack<double> stack = new Stack<double>();

        foreach (var t in postfix)
        {
            if (t.Type == TokenType.Number)
            {
                if (!double.TryParse(t.Text, NumberStyles.Float, CultureInfo.InvariantCulture, out double val))
                    throw new Exception($"Invalid number: {t.Text}");
                stack.Push(val);
            }
            else if (t.Type == TokenType.Operator)
            {
                if (stack.Count < 2) throw new Exception("Invalid expression");
                double b = stack.Pop();
                double a = stack.Pop();
                double res = 0;

                switch (t.Text)
                {
                    case "+": res = a + b; break;
                    case "-": res = a - b; break;
                    case "*": res = a * b; break;
                    case "/":
                        if (Math.Abs(b) < 1e-12) throw new Exception("Divide by zero");
                        res = a / b; break;
                    default:
                        throw new Exception($"Unknown operator {t.Text}");
                }
                stack.Push(res);
            }
            else
            {
                throw new Exception("Unexpected token in postfix expression");
            }
        }

        if (stack.Count != 1) throw new Exception("Invalid expression");
        return stack.Pop();
    }

    private static string FormatDouble(double d)
    {
        if (Math.Abs(d - Math.Round(d)) < 1e-10) return ((long)Math.Round(d)).ToString();
        return d.ToString("G10", CultureInfo.InvariantCulture);
    }
}