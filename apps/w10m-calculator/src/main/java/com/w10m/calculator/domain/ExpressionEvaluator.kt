package com.w10m.calculator.domain

import java.math.BigDecimal
import java.math.MathContext
import java.math.RoundingMode
import kotlin.math.abs
import kotlin.math.cos
import kotlin.math.ln
import kotlin.math.log10
import kotlin.math.pow
import kotlin.math.sin
import kotlin.math.sqrt
import kotlin.math.tan

sealed interface EvalResult {
    data class Value(val formatted: String) : EvalResult
    data class Error(val message: String) : EvalResult
}

object ExpressionEvaluator {

    private const val ERROR_GENERIC = "Erro"
    private const val ERROR_UNDEFINED = "Indefinido"

    private sealed interface Token {
        data class Number(val value: Double) : Token
        data class Operator(val symbol: Char) : Token
        data object UnaryMinus : Token
        data class Function(val name: String) : Token
        data object LeftParen : Token
        data object RightParen : Token
    }

    private class SyntaxErrorException : Exception()
    private class DomainErrorException : Exception()
    private class DivisionByZeroException : Exception()

    private val SUPPORTED_FUNCTIONS = setOf("sin", "cos", "tan", "log", "ln", "sqrt")

    fun evaluate(expr: String): EvalResult {
        return try {
            val tokens = tokenize(expr)
            val rpn = toRpn(tokens)
            val result = evaluateRpn(rpn)
            EvalResult.Value(formatResult(result))
        } catch (_: DivisionByZeroException) {
            EvalResult.Error(ERROR_UNDEFINED)
        } catch (_: SyntaxErrorException) {
            EvalResult.Error(ERROR_GENERIC)
        } catch (_: DomainErrorException) {
            EvalResult.Error(ERROR_GENERIC)
        } catch (_: Throwable) {
            EvalResult.Error(ERROR_GENERIC)
        }
    }

    private fun tokenize(raw: String): List<Token> {
        val input = raw.trim()
        if (input.isEmpty()) throw SyntaxErrorException()

        val tokens = mutableListOf<Token>()
        var index = 0
        var expectOperand = true

        while (index < input.length) {
            val ch = input[index]

            if (ch.isWhitespace()) {
                index++
                continue
            }

            when {
                ch.isDigit() || ch == '.' -> {
                    if (!expectOperand) throw SyntaxErrorException()
                    val start = index
                    var hasDot = false
                    var digitCount = 0
                    while (index < input.length) {
                        val c = input[index]
                        if (c.isDigit()) {
                            digitCount++
                            index++
                        } else if (c == '.') {
                            if (hasDot) throw SyntaxErrorException()
                            hasDot = true
                            index++
                        } else {
                            break
                        }
                    }
                    if (digitCount == 0) throw SyntaxErrorException()
                    // Support scientific notation (e.g. 1E+12, 1.5E-10) emitted by formatResult
                    if (index < input.length && input[index] == 'E') {
                        val expStart = index
                        var expIdx = index + 1
                        if (expIdx < input.length && (input[expIdx] == '+' || input[expIdx] == '-')) {
                            expIdx++
                        }
                        val expDigitsStart = expIdx
                        while (expIdx < input.length && input[expIdx].isDigit()) {
                            expIdx++
                        }
                        if (expIdx > expDigitsStart) {
                            index = expIdx
                        } else {
                            index = expStart
                        }
                    }
                    val number = input.substring(start, index).toDoubleOrNull()
                        ?: throw SyntaxErrorException()
                    tokens.add(Token.Number(number))
                    expectOperand = false
                }

                ch == 'π' -> {
                    if (!expectOperand) {
                        tokens.add(Token.Operator('*'))
                    }
                    tokens.add(Token.Number(Math.PI))
                    expectOperand = false
                    index++
                }

                ch.isLetter() -> {
                    val start = index
                    while (index < input.length && input[index].isLetter()) {
                        index++
                    }
                    val ident = input.substring(start, index).lowercase()
                    when (ident) {
                        "pi" -> {
                            if (!expectOperand) {
                                tokens.add(Token.Operator('*'))
                            }
                            tokens.add(Token.Number(Math.PI))
                            expectOperand = false
                        }

                        "e" -> {
                            if (!expectOperand) {
                                tokens.add(Token.Operator('*'))
                            }
                            tokens.add(Token.Number(Math.E))
                            expectOperand = false
                        }

                        in SUPPORTED_FUNCTIONS -> {
                            if (!expectOperand) {
                                tokens.add(Token.Operator('*'))
                            }
                            // Functions must be immediately followed by '(' (ignoring spaces)
                            var lookahead = index
                            while (lookahead < input.length && input[lookahead].isWhitespace()) {
                                lookahead++
                            }
                            if (lookahead >= input.length || input[lookahead] != '(') {
                                throw SyntaxErrorException()
                            }
                            tokens.add(Token.Function(ident))
                            expectOperand = true
                        }

                        else -> throw SyntaxErrorException()
                    }
                }

                ch == '(' -> {
                    if (!expectOperand) {
                        tokens.add(Token.Operator('*'))
                    }
                    tokens.add(Token.LeftParen)
                    expectOperand = true
                    index++
                }

                ch == ')' -> {
                    if (expectOperand) throw SyntaxErrorException()
                    tokens.add(Token.RightParen)
                    expectOperand = false
                    index++
                }

                ch == '-' || ch == '−' -> {
                    if (expectOperand) {
                        tokens.add(Token.UnaryMinus)
                    } else {
                        tokens.add(Token.Operator('-'))
                    }
                    expectOperand = true
                    index++
                }

                ch == '+' || ch == '*' || ch == '×' || ch == '/' || ch == '÷' || ch == '^' -> {
                    if (expectOperand) throw SyntaxErrorException()
                    val normalizedOp = when (ch) {
                        '×' -> '*'
                        '÷' -> '/'
                        else -> ch
                    }
                    tokens.add(Token.Operator(normalizedOp))
                    expectOperand = true
                    index++
                }

                else -> throw SyntaxErrorException()
            }
        }

        if (expectOperand) throw SyntaxErrorException()
        return tokens
    }

    private fun precedence(token: Token): Int = when (token) {
        is Token.Operator -> when (token.symbol) {
            '+', '-' -> 1
            '*', '/' -> 2
            '^' -> 4
            else -> 0
        }
        Token.UnaryMinus -> 3
        else -> 0
    }

    private fun isRightAssociative(token: Token): Boolean = when (token) {
        is Token.Operator -> token.symbol == '^'
        Token.UnaryMinus -> true
        else -> false
    }

    private fun toRpn(tokens: List<Token>): List<Token> {
        val output = mutableListOf<Token>()
        val operators = ArrayDeque<Token>()

        for (token in tokens) {
            when (token) {
                is Token.Number -> output.add(token)

                is Token.Function -> operators.addLast(token)

                Token.UnaryMinus -> {
                    // Prefix unary operator is pushed directly so e.g. 2^-3 evaluates as 2^(-3)
                    operators.addLast(token)
                }

                is Token.Operator -> {
                    val tokenPrec = precedence(token)
                    val rightAssoc = isRightAssociative(token)
                    while (operators.isNotEmpty()) {
                        val top = operators.last()
                        if (top is Token.Operator || top is Token.UnaryMinus) {
                            val topPrec = precedence(top)
                            val shouldPop = if (rightAssoc) topPrec > tokenPrec else topPrec >= tokenPrec
                            if (shouldPop) {
                                output.add(operators.removeLast())
                            } else {
                                break
                            }
                        } else {
                            break
                        }
                    }
                    operators.addLast(token)
                }

                Token.LeftParen -> operators.addLast(token)

                Token.RightParen -> {
                    var foundLeftParen = false
                    while (operators.isNotEmpty()) {
                        val top = operators.removeLast()
                        if (top is Token.LeftParen) {
                            foundLeftParen = true
                            break
                        }
                        output.add(top)
                    }
                    if (!foundLeftParen) throw SyntaxErrorException()
                    if (operators.isNotEmpty() && operators.last() is Token.Function) {
                        output.add(operators.removeLast())
                    }
                }
            }
        }

        while (operators.isNotEmpty()) {
            val top = operators.removeLast()
            if (top is Token.LeftParen || top is Token.RightParen) {
                throw SyntaxErrorException()
            }
            output.add(top)
        }

        return output
    }

    private fun evaluateRpn(rpn: List<Token>): Double {
        val stack = ArrayDeque<Double>()

        for (token in rpn) {
            when (token) {
                is Token.Number -> stack.addLast(token.value)

                Token.UnaryMinus -> {
                    if (stack.isEmpty()) throw SyntaxErrorException()
                    stack.addLast(-stack.removeLast())
                }

                is Token.Operator -> {
                    if (stack.size < 2) throw SyntaxErrorException()
                    val right = stack.removeLast()
                    val left = stack.removeLast()
                    val value = when (token.symbol) {
                        '+' -> left + right
                        '-' -> left - right
                        '*' -> left * right
                        '/' -> {
                            if (right == 0.0) throw DivisionByZeroException()
                            left / right
                        }
                        '^' -> {
                            if (left == 0.0 && right < 0.0) throw DivisionByZeroException()
                            left.pow(right)
                        }
                        else -> throw SyntaxErrorException()
                    }
                    if (!value.isFinite()) throw DomainErrorException()
                    stack.addLast(value)
                }

                is Token.Function -> {
                    if (stack.isEmpty()) throw SyntaxErrorException()
                    val arg = stack.removeLast()
                    val value = when (token.name) {
                        "sin" -> sin(arg)
                        "cos" -> cos(arg)
                        "tan" -> tan(arg)
                        "log" -> {
                            if (arg <= 0.0) throw DomainErrorException()
                            log10(arg)
                        }
                        "ln" -> {
                            if (arg <= 0.0) throw DomainErrorException()
                            ln(arg)
                        }
                        "sqrt" -> {
                            if (arg < 0.0) throw DomainErrorException()
                            sqrt(arg)
                        }
                        else -> throw SyntaxErrorException()
                    }
                    if (!value.isFinite()) throw DomainErrorException()
                    stack.addLast(value)
                }

                Token.LeftParen, Token.RightParen -> throw SyntaxErrorException()
            }
        }

        if (stack.size != 1) throw SyntaxErrorException()
        val finalValue = stack.removeLast()
        if (!finalValue.isFinite()) throw DomainErrorException()
        return finalValue
    }

    private fun formatResult(value: Double): String {
        val normalized = if (value == 0.0) 0.0 else value
        val bd = BigDecimal(normalized, MathContext(12, RoundingMode.HALF_UP))
            .stripTrailingZeros()
        val absVal = abs(normalized)
        return if (normalized != 0.0 && (absVal >= 1e12 || absVal < 1e-9)) {
            bd.toString()
        } else {
            val plain = bd.toPlainString()
            if (plain == "-0") "0" else plain
        }
    }
}
