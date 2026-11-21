package com.w10m.calculator.ui

import android.os.Bundle
import androidx.activity.ComponentActivity
import androidx.activity.compose.setContent
import androidx.compose.foundation.background
import androidx.compose.foundation.border
import androidx.compose.foundation.clickable
import androidx.compose.foundation.horizontalScroll
import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Box
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.Row
import androidx.compose.foundation.layout.RowScope
import androidx.compose.foundation.layout.Spacer
import androidx.compose.foundation.layout.fillMaxHeight
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.height
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.layout.systemBarsPadding
import androidx.compose.foundation.layout.width
import androidx.compose.foundation.rememberScrollState
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.Text
import androidx.compose.runtime.Composable
import androidx.compose.runtime.LaunchedEffect
import androidx.compose.runtime.getValue
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.remember
import androidx.compose.runtime.saveable.rememberSaveable
import androidx.compose.runtime.setValue
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.text.style.TextAlign
import androidx.compose.ui.text.style.TextOverflow
import androidx.compose.ui.unit.TextUnit
import androidx.compose.ui.unit.dp
import androidx.compose.ui.unit.sp
import com.w10m.calculator.domain.EvalResult
import com.w10m.calculator.domain.ExpressionEvaluator
import com.w10m.core.theme.W10mTheme
import com.w10m.core.theme.W10mThemeClient
import com.w10m.core.theme.W10mThemeState
import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.withContext

private enum class CalcKeyType {
    DIGIT,
    OPERATOR,
    EQUALS
}

private data class CalcKeySpec(
    val label: String,
    val type: CalcKeyType,
    val weight: Float = 1f,
    val onClick: () -> Unit
)

class CalculatorActivity : ComponentActivity() {

    override fun onCreate(savedInstanceState: Bundle?) {
        super.onCreate(savedInstanceState)

        setContent {
            var themeState by remember { mutableStateOf(W10mThemeState()) }

            LaunchedEffect(Unit) {
                themeState = withContext(Dispatchers.IO) {
                    W10mThemeClient(applicationContext).loadThemeState()
                }
            }

            W10mTheme(state = themeState) {
                CalculatorScreen()
            }
        }
    }
}

@Composable
private fun CalculatorScreen() {
    var expression by rememberSaveable { mutableStateOf("") }
    var historyText by rememberSaveable { mutableStateOf("") }
    var resultText by rememberSaveable { mutableStateOf("0") }
    var hasError by rememberSaveable { mutableStateOf(false) }
    var justEvaluated by rememberSaveable { mutableStateOf(false) }
    var isScientific by rememberSaveable { mutableStateOf(false) }

    fun clearAll() {
        expression = ""
        historyText = ""
        resultText = "0"
        hasError = false
        justEvaluated = false
    }

    fun appendDigitOrDot(token: String) {
        if (hasError || justEvaluated) {
            expression = if (token == ".") "0." else token
            historyText = ""
            hasError = false
            justEvaluated = false
        } else {
            expression += token
        }
        resultText = expression.ifEmpty { "0" }
    }

    fun appendOperator(op: String) {
        if (hasError) {
            clearAll()
            if (op == "-") {
                expression = "-"
                resultText = "-"
            }
            return
        }
        if (justEvaluated) {
            expression = resultText + op
            historyText = ""
            justEvaluated = false
        } else if (expression.isEmpty() && op == "-") {
            expression = "-"
        } else {
            expression += op
        }
        resultText = expression.ifEmpty { "0" }
    }

    fun appendFunction(funcCall: String) {
        if (hasError || justEvaluated) {
            expression = funcCall
            historyText = ""
            hasError = false
            justEvaluated = false
        } else {
            expression += funcCall
        }
        resultText = expression.ifEmpty { "0" }
    }

    fun appendConstantOrParen(token: String) {
        if (hasError || justEvaluated) {
            expression = token
            historyText = ""
            hasError = false
            justEvaluated = false
        } else {
            expression += token
        }
        resultText = expression.ifEmpty { "0" }
    }

    fun toggleSign() {
        if (hasError) {
            clearAll()
            return
        }
        val current = if (justEvaluated) resultText else expression
        if (current.isEmpty() || current == "0") {
            expression = "-"
            resultText = "-"
            justEvaluated = false
            return
        }
        val toggled = if (current.startsWith("-")) {
            current.removePrefix("-")
        } else {
            "-$current"
        }
        expression = toggled
        resultText = toggled.ifEmpty { "0" }
        justEvaluated = false
    }

    fun backspace() {
        if (hasError) {
            clearAll()
            return
        }
        if (justEvaluated) {
            expression = resultText
            historyText = ""
            justEvaluated = false
        }
        if (expression.isEmpty()) {
            resultText = "0"
            return
        }
        val functionSuffixes = listOf("sqrt(", "sin(", "cos(", "tan(", "log(", "ln(", "pi")
        val matchedSuffix = functionSuffixes.firstOrNull { expression.endsWith(it) }
        expression = if (matchedSuffix != null) {
            expression.dropLast(matchedSuffix.length)
        } else {
            expression.dropLast(1)
        }
        resultText = expression.ifEmpty { "0" }
    }

    fun evaluateNow() {
        val target = expression.ifBlank { if (hasError) "" else resultText }
        if (target.isBlank()) return
        when (val eval = ExpressionEvaluator.evaluate(target)) {
            is EvalResult.Value -> {
                historyText = "${formatDisplayExpression(target)} ="
                expression = eval.formatted
                resultText = eval.formatted
                hasError = false
                justEvaluated = true
            }
            is EvalResult.Error -> {
                historyText = formatDisplayExpression(target)
                resultText = eval.message
                hasError = true
                justEvaluated = true
            }
        }
    }

    val colorScheme = MaterialTheme.colorScheme
    val displayScrollState = rememberScrollState()
    val primaryDisplay = if (hasError || justEvaluated) {
        resultText
    } else {
        formatDisplayExpression(expression.ifEmpty { "0" })
    }

    LaunchedEffect(primaryDisplay) {
        displayScrollState.scrollTo(displayScrollState.maxValue)
    }

    Column(
        modifier = Modifier
            .fillMaxSize()
            .background(colorScheme.background)
            .systemBarsPadding()
    ) {
        // Mode header: Padrão / Científica
        Row(
            modifier = Modifier
                .fillMaxWidth()
                .padding(horizontal = 16.dp, vertical = 10.dp),
            horizontalArrangement = Arrangement.spacedBy(24.dp),
            verticalAlignment = Alignment.CenterVertically
        ) {
            ModeToggleTab(
                label = "Padrão",
                selected = !isScientific,
                onClick = { isScientific = false }
            )
            ModeToggleTab(
                label = "Científica",
                selected = isScientific,
                onClick = { isScientific = true }
            )
        }

        // Display area
        Column(
            modifier = Modifier
                .fillMaxWidth()
                .weight(if (isScientific) 0.28f else 0.36f)
                .padding(horizontal = 16.dp, vertical = 8.dp),
            verticalArrangement = Arrangement.Bottom,
            horizontalAlignment = Alignment.End
        ) {
            Text(
                text = historyText,
                color = colorScheme.onSurfaceVariant,
                style = MaterialTheme.typography.titleMedium,
                fontWeight = FontWeight.Normal,
                maxLines = 1,
                overflow = TextOverflow.Ellipsis,
                textAlign = TextAlign.End,
                modifier = Modifier.fillMaxWidth()
            )
            Spacer(modifier = Modifier.height(6.dp))
            Box(
                modifier = Modifier
                    .fillMaxWidth()
                    .horizontalScroll(displayScrollState),
                contentAlignment = Alignment.CenterEnd
            ) {
                Text(
                    text = primaryDisplay,
                    color = colorScheme.onBackground,
                    fontSize = computeDisplayFontSize(primaryDisplay.length),
                    fontWeight = FontWeight.Light,
                    maxLines = 1,
                    softWrap = false,
                    textAlign = TextAlign.End
                )
            }
        }

        // Scientific function rows (shown only in Científica mode)
        if (isScientific) {
            val scientificRows = listOf(
                listOf(
                    CalcKeySpec("sin", CalcKeyType.OPERATOR) { appendFunction("sin(") },
                    CalcKeySpec("cos", CalcKeyType.OPERATOR) { appendFunction("cos(") },
                    CalcKeySpec("tan", CalcKeyType.OPERATOR) { appendFunction("tan(") },
                    CalcKeySpec("log", CalcKeyType.OPERATOR) { appendFunction("log(") },
                    CalcKeySpec("ln", CalcKeyType.OPERATOR) { appendFunction("ln(") }
                ),
                listOf(
                    CalcKeySpec("(", CalcKeyType.OPERATOR) { appendConstantOrParen("(") },
                    CalcKeySpec(")", CalcKeyType.OPERATOR) { appendConstantOrParen(")") },
                    CalcKeySpec("√", CalcKeyType.OPERATOR) { appendFunction("sqrt(") },
                    CalcKeySpec("^", CalcKeyType.OPERATOR) { appendOperator("^") },
                    CalcKeySpec("π", CalcKeyType.OPERATOR) { appendConstantOrParen("pi") }
                )
            )

            Column(
                modifier = Modifier
                    .fillMaxWidth()
                    .weight(0.22f)
            ) {
                scientificRows.forEach { row ->
                    Row(
                        modifier = Modifier
                            .fillMaxWidth()
                            .weight(1f)
                    ) {
                        row.forEach { key ->
                            CalcKeyButton(
                                spec = key,
                                fontSize = 18.sp
                            )
                        }
                    }
                }
            }
        }

        // Standard keypad rows
        val standardRows = listOf(
            listOf(
                CalcKeySpec("C", CalcKeyType.OPERATOR) { clearAll() },
                CalcKeySpec(if (isScientific) "e" else "±", CalcKeyType.OPERATOR) {
                    if (isScientific) appendConstantOrParen("e") else toggleSign()
                },
                CalcKeySpec("⌫", CalcKeyType.OPERATOR) { backspace() },
                CalcKeySpec("÷", CalcKeyType.OPERATOR) { appendOperator("/") }
            ),
            listOf(
                CalcKeySpec("7", CalcKeyType.DIGIT) { appendDigitOrDot("7") },
                CalcKeySpec("8", CalcKeyType.DIGIT) { appendDigitOrDot("8") },
                CalcKeySpec("9", CalcKeyType.DIGIT) { appendDigitOrDot("9") },
                CalcKeySpec("×", CalcKeyType.OPERATOR) { appendOperator("*") }
            ),
            listOf(
                CalcKeySpec("4", CalcKeyType.DIGIT) { appendDigitOrDot("4") },
                CalcKeySpec("5", CalcKeyType.DIGIT) { appendDigitOrDot("5") },
                CalcKeySpec("6", CalcKeyType.DIGIT) { appendDigitOrDot("6") },
                CalcKeySpec("−", CalcKeyType.OPERATOR) { appendOperator("-") }
            ),
            listOf(
                CalcKeySpec("1", CalcKeyType.DIGIT) { appendDigitOrDot("1") },
                CalcKeySpec("2", CalcKeyType.DIGIT) { appendDigitOrDot("2") },
                CalcKeySpec("3", CalcKeyType.DIGIT) { appendDigitOrDot("3") },
                CalcKeySpec("+", CalcKeyType.OPERATOR) { appendOperator("+") }
            ),
            if (isScientific) {
                listOf(
                    CalcKeySpec("±", CalcKeyType.OPERATOR) { toggleSign() },
                    CalcKeySpec("0", CalcKeyType.DIGIT) { appendDigitOrDot("0") },
                    CalcKeySpec(".", CalcKeyType.DIGIT) { appendDigitOrDot(".") },
                    CalcKeySpec("=", CalcKeyType.EQUALS) { evaluateNow() }
                )
            } else {
                listOf(
                    CalcKeySpec("0", CalcKeyType.DIGIT, weight = 2f) { appendDigitOrDot("0") },
                    CalcKeySpec(".", CalcKeyType.DIGIT) { appendDigitOrDot(".") },
                    CalcKeySpec("=", CalcKeyType.EQUALS) { evaluateNow() }
                )
            }
        )

        Column(
            modifier = Modifier
                .fillMaxWidth()
                .weight(if (isScientific) 0.50f else 0.64f)
        ) {
            standardRows.forEach { row ->
                Row(
                    modifier = Modifier
                        .fillMaxWidth()
                        .weight(1f)
                ) {
                    row.forEach { key ->
                        CalcKeyButton(
                            spec = key,
                            fontSize = if (key.type == CalcKeyType.DIGIT) 26.sp else 22.sp
                        )
                    }
                }
            }
        }
    }
}

@Composable
private fun ModeToggleTab(
    label: String,
    selected: Boolean,
    onClick: () -> Unit
) {
    val colorScheme = MaterialTheme.colorScheme
    Column(
        modifier = Modifier
            .clickable(onClick = onClick)
            .padding(vertical = 4.dp)
    ) {
        Text(
            text = label,
            color = if (selected) colorScheme.onBackground else colorScheme.onSurfaceVariant,
            style = MaterialTheme.typography.titleLarge,
            fontWeight = if (selected) FontWeight.Normal else FontWeight.Light
        )
        Spacer(modifier = Modifier.height(4.dp))
        Box(
            modifier = Modifier
                .width(36.dp)
                .height(2.dp)
                .background(if (selected) colorScheme.primary else Color.Transparent)
        )
    }
}

@Composable
private fun RowScope.CalcKeyButton(
    spec: CalcKeySpec,
    fontSize: TextUnit
) {
    val colorScheme = MaterialTheme.colorScheme
    val backgroundColor: Color = when (spec.type) {
        CalcKeyType.DIGIT -> colorScheme.background
        CalcKeyType.OPERATOR -> colorScheme.surface
        CalcKeyType.EQUALS -> colorScheme.primary
    }
    val contentColor: Color = when (spec.type) {
        CalcKeyType.EQUALS -> colorScheme.onPrimary
        else -> colorScheme.onBackground
    }

    Box(
        modifier = Modifier
            .weight(spec.weight)
            .fillMaxHeight()
            .background(backgroundColor)
            .border(width = 0.5.dp, color = colorScheme.outline)
            .clickable(onClick = spec.onClick),
        contentAlignment = Alignment.Center
    ) {
        Text(
            text = spec.label,
            color = contentColor,
            fontSize = fontSize,
            fontWeight = if (spec.type == CalcKeyType.DIGIT) FontWeight.Light else FontWeight.Normal,
            maxLines = 1
        )
    }
}

private fun formatDisplayExpression(expr: String): String {
    return expr
        .replace("*", "×")
        .replace("/", "÷")
        .replace("sqrt(", "√(")
        .replace("pi", "π")
}

private fun computeDisplayFontSize(length: Int): TextUnit = when {
    length <= 9 -> 54.sp
    length <= 14 -> 40.sp
    length <= 20 -> 30.sp
    else -> 24.sp
}
