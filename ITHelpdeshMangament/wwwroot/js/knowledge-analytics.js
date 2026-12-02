/* wwwroot/js/knowledge-analytics.js
   Charts for Knowledge Base analytics. Data comes from
   <script id="knowledgeAnalyticsData" type="application/json">. */
(function () {
    'use strict';

    document.addEventListener('DOMContentLoaded', function () {
        var dataElement = document.getElementById('knowledgeAnalyticsData');
        if (!dataElement || typeof Chart === 'undefined') return;

        var data = JSON.parse(dataElement.textContent);

        Chart.defaults.font.family = "'Inter', system-ui, sans-serif";
        Chart.defaults.color = '#6b7280';

        var statusColors = {
            Draft: '#94a3b8',
            Published: '#22c55e',
            Archived: '#a855f7'
        };

        var statusCanvas = document.getElementById('articleStatusChart');
        if (statusCanvas && data.statusLabels.length > 0) {
            new Chart(statusCanvas, {
                type: 'doughnut',
                data: {
                    labels: data.statusLabels,
                    datasets: [{
                        data: data.statusValues,
                        backgroundColor: data.statusLabels.map(function (label) {
                            return statusColors[label] || '#6366f1';
                        }),
                        borderColor: '#fff',
                        borderWidth: 3,
                        hoverOffset: 6
                    }]
                },
                options: {
                    responsive: true,
                    maintainAspectRatio: false,
                    cutout: '68%',
                    plugins: {
                        legend: {
                            position: 'bottom',
                            labels: { usePointStyle: true, pointStyle: 'circle', padding: 18 }
                        }
                    }
                }
            });
        }

        var categoryCanvas = document.getElementById('articleCategoryChart');
        if (categoryCanvas && data.categoryLabels.length > 0) {
            new Chart(categoryCanvas, {
                type: 'bar',
                data: {
                    labels: data.categoryLabels,
                    datasets: [
                        {
                            label: 'Articles',
                            data: data.categoryValues,
                            backgroundColor: '#4f46e5',
                            borderRadius: 6,
                            maxBarThickness: 32
                        },
                        {
                            label: 'Views',
                            data: data.categoryViews,
                            backgroundColor: '#c4b5fd',
                            borderRadius: 6,
                            maxBarThickness: 32
                        }
                    ]
                },
                options: {
                    responsive: true,
                    maintainAspectRatio: false,
                    plugins: {
                        legend: {
                            position: 'bottom',
                            labels: { usePointStyle: true, pointStyle: 'circle', padding: 18 }
                        }
                    },
                    scales: {
                        x: { grid: { display: false } },
                        y: { beginAtZero: true, grid: { color: '#f1f2f6' }, ticks: { precision: 0 } }
                    }
                }
            });
        }
    });
})();