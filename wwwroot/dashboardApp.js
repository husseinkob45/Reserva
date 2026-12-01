(function () {
    "use strict";

    angular.module("adminApp")
        .controller("DashboardCtrl", DashboardCtrl);

    DashboardCtrl.$inject = ["$http", "$q", "$rootScope", "$timeout", "$window"];
    function DashboardCtrl($http, $q, $rootScope, $timeout, $window) {
        var vm = this;
        var fetchId = 0;
        var analyticsRequestId = 0;
        var reservations = [];
        var phoneNumbers = [];
        var devices = [];
        vm.summary = {
            totalDevices: 0,
            totalClients: 0,
            activeReservations: 0
        };
        vm.summaryError = "";
        vm.loading = true;
        vm.analyticsLoading = true;
        vm.analyticsError = "";
        vm.analytics = {
            reservationCount: 0,
            activeCount: 0,
            deviceUsage: [],
            topDevice: null
        };
        vm.timeRange = "30";
        vm.timeRanges = [
            { value: "7", label: "Last 7 days" },
            { value: "30", label: "Last 30 days" },
            { value: "90", label: "Last 90 days" },
            { value: "all", label: "All time" }
        ];

        function getThemeColors() {
            var styles = $window.getComputedStyle($window.document.documentElement);
            return {
                muted: styles.getPropertyValue("--dashboard-muted").trim(),
                line: styles.getPropertyValue("--dashboard-line").trim()
            };
        }

        function updateChartTheme() {
            var colors = getThemeColors();
            [vm.chart, vm.usageChart].forEach(function (chart) {
                if (!chart) {
                    return;
                }

                chart.options.scales.x.ticks.color = colors.muted;
                chart.options.scales.x.grid.color = colors.line;
                chart.options.scales.y.ticks.color = colors.muted;
                chart.options.scales.y.grid.color = colors.line;
                chart.update();
            });
        }

        function renderSummaryChart() {
            var canvas = $window.document.getElementById("dashboardChart");
            if (!canvas) {
                return;
            }

            var colors = getThemeColors();
            if (vm.chart) {
                vm.chart.destroy();
            }

            vm.chart = new $window.Chart(canvas, {
                type: "bar",
                data: {
                    labels: ["Devices", "Clients", "Active reservations"],
                    datasets: [{
                        data: [
                            vm.summary.totalDevices,
                            vm.summary.totalClients,
                            vm.summary.activeReservations
                        ],
                        backgroundColor: ["#3979ef", "#14a89b", "#627ea5"],
                        borderRadius: 7,
                        maxBarThickness: 52
                    }]
                },
                options: {
                    responsive: true,
                    maintainAspectRatio: false,
                    plugins: {
                        legend: {
                            display: false
                        }
                    },
                    scales: {
                        x: {
                            ticks: { color: colors.muted },
                            grid: { color: colors.line }
                        },
                        y: {
                            beginAtZero: true,
                            ticks: { precision: 0, color: colors.muted },
                            grid: { color: colors.line }
                        }
                    }
                }
            });
        }

        function getRangeStart() {
            if (vm.timeRange === "all") {
                return null;
            }

            var start = new Date();
            start.setHours(0, 0, 0, 0);
            start.setDate(start.getDate() - parseInt(vm.timeRange, 10) + 1);
            return start;
        }

        function rebuildAnalytics() {
            var start = getRangeStart();
            var now = new Date();
            var phoneById = {};
            var deviceById = {};
            var usageByDevice = {};
            var matchingReservations = reservations.filter(function (reservation) {
                var beginDate = new Date(reservation.bed);
                return !isNaN(beginDate.getTime()) && beginDate <= now && (!start || beginDate >= start);
            });

            phoneNumbers.forEach(function (phone) {
                phoneById[phone.id] = phone;
            });
            devices.forEach(function (device) {
                deviceById[device.id] = device;
            });

            var activeCount = 0;
            matchingReservations.forEach(function (reservation) {
                if (reservation.eed == null) {
                    activeCount++;
                }

                var phone = phoneById[reservation.phoneNumberId];
                var device = phone && deviceById[phone.deviceId];
                if (device) {
                    usageByDevice[device.id] = usageByDevice[device.id] || {
                        deviceId: device.id,
                        deviceName: device.name,
                        count: 0
                    };
                    usageByDevice[device.id].count++;
                }
            });

            var deviceUsage = Object.keys(usageByDevice).map(function (deviceId) {
                return usageByDevice[deviceId];
            }).sort(function (left, right) {
                return right.count - left.count || left.deviceName.localeCompare(right.deviceName);
            }).slice(0, 10);

            vm.analytics = {
                reservationCount: matchingReservations.length,
                activeCount: activeCount,
                deviceUsage: deviceUsage,
                topDevice: deviceUsage.length ? deviceUsage[0] : null
            };

            $timeout(renderUsageChart, 100);
        }

        function renderUsageChart() {
            if (vm.loading || vm.analyticsLoading) {
                return;
            }

            var canvas = $window.document.getElementById("deviceUsageChart");
            if (!canvas) {
                return;
            }

            var colors = getThemeColors();
            var data = {
                labels: vm.analytics.deviceUsage.map(function (item) {
                    return item.deviceName;
                }),
                datasets: [{
                    label: "Reservations",
                    data: vm.analytics.deviceUsage.map(function (item) {
                        return item.count;
                    }),
                    backgroundColor: "#14a89b",
                    borderRadius: 5
                }]
            };

            if (vm.usageChart) {
                vm.usageChart.data = data;
                vm.usageChart.options.scales.x.ticks.color = colors.muted;
                vm.usageChart.options.scales.x.grid.color = colors.line;
                vm.usageChart.options.scales.y.ticks.color = colors.muted;
                vm.usageChart.options.scales.y.grid.color = colors.line;
                vm.usageChart.update();
                return;
            }

            vm.usageChart = new $window.Chart(canvas, {
                type: "bar",
                data: data,
                options: {
                    indexAxis: "y",
                    responsive: true,
                    maintainAspectRatio: false,
                    plugins: {
                        legend: { display: false },
                        tooltip: {
                            callbacks: {
                                label: function (context) {
                                    return " " + context.parsed.x + " reservation(s)";
                                }
                            }
                        }
                    },
                    onClick: function (event, elements) {
                        if (elements.length) {
                            var selectedDevice = vm.analytics.deviceUsage[elements[0].index];
                            if (selectedDevice) {
                                $rootScope.$applyAsync(function () {
                                    vm.openDeviceInsight(selectedDevice.deviceName);
                                });
                            }
                        }
                    },
                    scales: {
                        x: {
                            beginAtZero: true,
                            ticks: { precision: 0, color: colors.muted },
                            grid: { color: colors.line }
                        },
                        y: {
                            ticks: { color: colors.muted },
                            grid: { display: false }
                        }
                    }
                }
            });
        }

        vm.loadAnalytics = function () {
            var currentRequestId = ++analyticsRequestId;
            vm.analyticsLoading = true;
            vm.analyticsError = "";
            $q.all([
                $http.get("/api/reservationsapi/GetAllReservations"),
                $http.get("/api/phonenumbersapi/GetAllPhoneNumbers"),
                $http.get("/api/devicesapi/GetAllDevices")
            ]).then(function (responses) {
                if (currentRequestId !== analyticsRequestId) {
                    return;
                }

                reservations = responses[0].data;
                phoneNumbers = responses[1].data;
                devices = responses[2].data;
                rebuildAnalytics();
            }).catch(function (error) {
                if (currentRequestId !== analyticsRequestId) {
                    return;
                }

                console.error("Dashboard reservation analytics load failed:", error);
                vm.analyticsError = "Reservation analytics could not be loaded.";
            }).finally(function () {
                if (currentRequestId !== analyticsRequestId) {
                    return;
                }

                vm.analyticsLoading = false;
                if (!vm.loading) {
                    $timeout(renderUsageChart, 100);
                }
            });
        };

        vm.applyTimeRange = function () {
            rebuildAnalytics();
        };

        vm.openActiveReservations = function () {
            vm.openReservationsInsight({ type: "active" });
        };

        vm.openPeriodReservations = function () {
            vm.openReservationsInsight({
                type: "period",
                start: getRangeStart(),
                end: new Date()
            });
        };

        vm.openReservationsInsight = function (filter) {
            $rootScope.$broadcast("dashboardQuickInsight", filter);
            $rootScope.$broadcast("dashboardNavigate", "reservations");
        };

        vm.openDeviceInsight = function (deviceName) {
            $rootScope.$broadcast("dashboardQuickInsight", {
                type: "device",
                deviceName: deviceName
            });
            $rootScope.$broadcast("dashboardNavigate", "devices");
        };

        vm.fetchSummary = function () {
            vm.summaryError = "";
            var currentFetchId = ++fetchId;
            vm.loading = true;
            if (vm.chart) {
                vm.chart.destroy();
                vm.chart = null;
            }
            if (vm.usageChart) {
                vm.usageChart.destroy();
                vm.usageChart = null;
            }

            $http.get("/api/reportsapi/GetDashboardSummary")
                .then(function (res) {
                    if (currentFetchId !== fetchId) return;
                    vm.summary = res.data;
                })
                .catch(function (error) {
                    if (currentFetchId !== fetchId) return;
                    console.error("Dashboard summary load failed:", error);
                    vm.summaryError = "Workspace totals could not be loaded. Please try again.";
                })
                .finally(function () {
                    if (currentFetchId !== fetchId) {
                        return;
                    }

                    vm.loading = false;
                    $timeout(renderSummaryChart, 0);
                    $timeout(renderUsageChart, 0);
                });
        };

        $rootScope.$on("tabChanged", function (event, newTab) {
            if (newTab === "dashboard") {
                vm.fetchSummary();
            }
        });

        $rootScope.$on("dashboardRefresh", function () {
            vm.fetchSummary();
        });

        $rootScope.$on("reservationChanged", function () {
            vm.loadAnalytics();
        });

        $rootScope.$on("themeChanged", updateChartTheme);

        vm.fetchSummary();
        vm.loadAnalytics();
    }
})();
