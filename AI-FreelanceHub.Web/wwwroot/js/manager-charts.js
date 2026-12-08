// Manager dashboard charts. Uses the existing monthly database results.
(function () {
    "use strict";

    const svgNamespace = "http://www.w3.org/2000/svg";
    const monthFormatter = new Intl.DateTimeFormat("en", { month: "short", timeZone: "UTC" });
    const fullMonthFormatter = new Intl.DateTimeFormat("en", { month: "long", year: "numeric", timeZone: "UTC" });
    const moneyFormatter = new Intl.NumberFormat("en", { minimumFractionDigits: 2, maximumFractionDigits: 2 });
    const axisFormatter = new Intl.NumberFormat("en", { notation: "compact", maximumFractionDigits: 2 });

    function svgElement(name, attributes, content) {
        const element = document.createElementNS(svgNamespace, name);

        Object.entries(attributes || {}).forEach(([key, value]) => {
            element.setAttribute(key, String(value));
        });

        if (content !== undefined) {
            element.textContent = content;
        }

        return element;
    }

    function monthDate(month) {
        return new Date(month + "-01T00:00:00Z");
    }

    // Round the axis to readable intervals without clipping any value.
    function axisScale(values, integerOnly) {
        const maximum = Math.max(0, ...values);
        const roughStep = maximum > 0 ? maximum / 4 : 1;
        const magnitude = Math.pow(10, Math.floor(Math.log10(roughStep)));
        const normalized = roughStep / magnitude;
        const multiplier = [1, 2, 5, 10].find(value => value >= normalized) || 10;
        const step = Math.max(integerOnly ? 1 : 0.01, multiplier * magnitude);
        const ticks = Math.max(1, Math.ceil(maximum / step));

        return { step, ticks, maximum: step * ticks };
    }

    function renderChart(container, rows, isRevenue) {
        const values = rows.map(row => Number(isRevenue ? row.Revenue : row.Projects));
        const scale = axisScale(values, !isRevenue);
        const width = Math.max(260, Math.round(container.clientWidth || 500));
        const height = 238;
        const left = isRevenue ? 54 : 32;
        const right = 12;
        const top = 12;
        const bottom = height - 42;
        const plotWidth = width - left - right;
        const plotHeight = bottom - top;
        const slot = plotWidth / rows.length;
        const xAt = index => left + slot * (index + 0.5);
        const yAt = value => bottom - value / scale.maximum * plotHeight;
        const labelInterval = slot < 32 ? 2 : 1;
        const svg = svgElement("svg", {
            viewBox: `0 0 ${width} ${height}`,
            role: "group",
            "aria-label": isRevenue ? "Monthly platform fee revenue in LKR" : "Monthly projects posted"
        });

        container.replaceChildren(svg);

        const tooltip = document.createElement("div");
        tooltip.className = "manager-chart-tooltip";
        tooltip.hidden = true;
        tooltip.setAttribute("role", "tooltip");
        container.appendChild(tooltip);

        function showTooltip(index) {
            const month = fullMonthFormatter.format(monthDate(rows[index].Month));
            const value = isRevenue ? "LKR " + moneyFormatter.format(values[index]) : values[index] + " projects";
            tooltip.textContent = month + " · " + value;
            tooltip.hidden = false;
            const tooltipWidth = tooltip.offsetWidth;
            tooltip.style.left = Math.max(0, Math.min(width - tooltipWidth, xAt(index) - tooltipWidth / 2)) + "px";
            tooltip.style.top = Math.max(0, yAt(values[index]) - tooltip.offsetHeight - 8) + "px";
        }

        function addInteraction(mark, index) {
            const month = fullMonthFormatter.format(monthDate(rows[index].Month));
            const value = isRevenue ? "LKR " + moneyFormatter.format(values[index]) : values[index] + " projects";
            mark.setAttribute("tabindex", "0");
            mark.setAttribute("role", "img");
            mark.setAttribute("aria-label", month + ": " + value);
            mark.setAttribute("class", "chart-interactive");
            mark.addEventListener("pointerenter", () => showTooltip(index));
            mark.addEventListener("pointerleave", () => { tooltip.hidden = true; });
            mark.addEventListener("focus", () => showTooltip(index));
            mark.addEventListener("blur", () => { tooltip.hidden = true; });
        }

        // Draw numerical axis labels and grid lines.
        for (let tick = 0; tick <= scale.ticks; tick++) {
            const value = tick * scale.step;
            const y = yAt(value);

            svg.appendChild(svgElement("line", {
                x1: left, y1: y, x2: width - right, y2: y, class: "chart-gridline"
            }));
            svg.appendChild(svgElement("text", {
                x: left - 8, y: y + 4, "text-anchor": "end", class: "chart-axis-label"
            }, axisFormatter.format(value)));
        }

        rows.forEach((row, index) => {
            if (index % labelInterval !== 0 && index !== rows.length - 1) {
                return;
            }

            // Avoid overlapping the final label on narrow screens.
            if (labelInterval === 2 && index === rows.length - 2) {
                return;
            }

            const month = monthDate(row.Month);
            svg.appendChild(svgElement("text", {
                x: xAt(index), y: bottom + 18, "text-anchor": "middle", class: "chart-axis-label"
            }, monthFormatter.format(month)));

            if (index === 0 || month.getUTCMonth() === 0) {
                svg.appendChild(svgElement("text", {
                    x: xAt(index), y: bottom + 32, "text-anchor": "middle", class: "chart-axis-label"
                }, String(month.getUTCFullYear())));
            }
        });

        if (!isRevenue) {
            // Vertical bars for projects, including a visible marker for zero.
            values.forEach((value, index) => {
                const barWidth = Math.min(30, slot * 0.62);
                const barHeight = Math.max(2, bottom - yAt(value));
                const bar = svgElement("rect", {
                    x: xAt(index) - barWidth / 2, y: bottom - barHeight,
                    width: barWidth, height: barHeight, rx: 3,
                    fill: value === 0 ? "#CBD5E1" : "#4F46E5"
                });
                addInteraction(bar, index);
                svg.appendChild(bar);
            });
        } else {
            // Smooth segments stay within the values at each pair of months.
            const points = values.map((value, index) => ({ x: xAt(index), y: yAt(value) }));
            let linePath = `M ${points[0].x} ${points[0].y}`;

            for (let index = 1; index < points.length; index++) {
                const previous = points[index - 1];
                const current = points[index];
                const midpoint = (previous.x + current.x) / 2;
                linePath += ` C ${midpoint} ${previous.y}, ${midpoint} ${current.y}, ${current.x} ${current.y}`;
            }

            const areaPath = linePath + ` L ${points[points.length - 1].x} ${bottom} L ${points[0].x} ${bottom} Z`;
            svg.appendChild(svgElement("path", { d: areaPath, fill: "#CCFBF1", "fill-opacity": 0.8 }));
            svg.appendChild(svgElement("path", {
                d: linePath, fill: "none", stroke: "#0D9488", "stroke-width": 2.5,
                "stroke-linecap": "round", "stroke-linejoin": "round"
            }));

            points.forEach((point, index) => {
                const dot = svgElement("circle", {
                    cx: point.x, cy: point.y, r: 4, fill: "#FFFFFF", stroke: "#0D9488", "stroke-width": 2
                });
                addInteraction(dot, index);
                svg.appendChild(dot);
            });
        }
    }

    function initializeCharts() {
        const chartGrid = document.querySelector(".manager-visual-charts[data-trends]");
        if (!chartGrid) {
            return;
        }

        try {
            const rows = JSON.parse(chartGrid.dataset.trends);
            if (!Array.isArray(rows) || rows.length === 0) {
                return;
            }

            chartGrid.querySelectorAll("[data-chart]").forEach(container => {
                let previousWidth = 0;
                function redraw() {
                    const currentWidth = container.clientWidth;
                    if (currentWidth > 0 && currentWidth !== previousWidth) {
                        previousWidth = currentWidth;
                        renderChart(container, rows, container.dataset.chart === "revenue");
                    }
                }

                redraw();
                if (typeof ResizeObserver !== "undefined") {
                    const observer = new ResizeObserver(redraw);
                    observer.observe(container);
                } else {
                    window.addEventListener("resize", redraw);
                }
            });
        } catch (error) {
            console.error("Unable to render manager charts:", error);
            chartGrid.querySelectorAll("[data-chart]").forEach(container => {
                container.textContent = "Chart unavailable. See the monthly breakdown below.";
            });
        }
    }

    if (document.readyState === "loading") {
        document.addEventListener("DOMContentLoaded", initializeCharts);
    } else {
        initializeCharts();
    }
})();
