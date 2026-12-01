(function () {
    "use strict";

    angular.module("adminApp", ["ui.bootstrap"])
        .config(["$httpProvider", function ($httpProvider) {
            $httpProvider.interceptors.push(["$q", "$rootScope", "$timeout", "$window",
                function ($q, $rootScope, $timeout, $window) {
                    var messageTimer;
                    var messageVersion = 0;

                    function showMessage(text, type) {
                        var currentVersion = ++messageVersion;
                        $rootScope.$broadcast("dashboardMessage", {
                            text: text,
                            type: type
                        });

                        if (messageTimer) {
                            $timeout.cancel(messageTimer);
                        }

                        messageTimer = $timeout(function () {
                            if (currentVersion === messageVersion) {
                                $rootScope.$broadcast("dashboardMessage", null);
                            }
                        }, 6000);
                    }

                    function getErrorMessage(error) {
                        var data = error.data;
                        if (data && typeof data.message === "string") {
                            return data.message;
                        }

                        if (data && data.errors) {
                            var fields = Object.keys(data.errors);
                            for (var i = 0; i < fields.length; i++) {
                                var messages = data.errors[fields[i]];
                                if (messages && messages.length) {
                                    return messages[0];
                                }
                            }
                        }

                        if (data && typeof data.detail === "string" && data.detail) {
                            return data.detail;
                        }

                        if (error.status === 0) {
                            return "Unable to connect to the server. Check your connection and try again.";
                        }

                        if (error.status >= 500) {
                            return "The server could not complete the operation. Please try again or contact an administrator.";
                        }

                        return "The request failed. Check the provided information and try again.";
                    }

                    return {
                        response: function (response) {
                            if (response.data && typeof response.data.message === "string") {
                                showMessage(response.data.message, "success");
                            }
                            return response;
                        },
                        responseError: function (error) {
                            if (error.status === 401) {
                                $window.location.assign("/Account/Login");
                                return $q.reject(error);
                            }

                            showMessage(getErrorMessage(error), "error");
                            return $q.reject(error);
                        }
                    };
                }
            ]);
        }])
        .controller("MainCtrl", MainCtrl);

    MainCtrl.$inject = ["$rootScope", "$uibModal", "$window"];
    function MainCtrl($rootScope, $uibModal, $window) {
        var vm = this;

        vm.tab = "dashboard";
        vm.sidebarCollapsed = $window.innerWidth < 992;
        vm.reportsExpanded = false;
        vm.message = null;
        vm.darkMode = $window.localStorage.getItem("reserva.darkMode") === "true";
        $window.document.documentElement.classList.toggle("dark-mode", vm.darkMode);

        vm.setDarkMode = function (enabled) {
            vm.darkMode = !!enabled;
            $window.localStorage.setItem("reserva.darkMode", vm.darkMode ? "true" : "false");
            $window.document.documentElement.classList.toggle("dark-mode", vm.darkMode);
            $rootScope.$broadcast("themeChanged", vm.darkMode);
        };

        vm.showTab = function (name) {
            vm.tab = name;
            if (name === "clientsreport" || name === "devicesreport") {
                vm.reportsExpanded = true;
            }
            $rootScope.$broadcast("tabChanged", name);
        };

        $rootScope.$on("dashboardNavigate", function (event, name) {
            vm.showTab(name);
        });

        vm.toggleSidebar = function () {
            vm.sidebarCollapsed = !vm.sidebarCollapsed;
        };

        vm.toggleReports = function () {
            if (vm.sidebarCollapsed) {
                vm.sidebarCollapsed = false;
                vm.reportsExpanded = true;
                return;
            }
            vm.reportsExpanded = !vm.reportsExpanded;
        };

        vm.openChangePasswordModal = function () {
            var tokenInput = $window.document.querySelector(
                ".profile-logout-form input[name='__RequestVerificationToken']");
            if (!tokenInput || !tokenInput.value) {
                console.error("The anti-forgery token for changing the password was not found.");
                vm.message = {
                    text: "Unable to open password change. Refresh the page and try again.",
                    type: "error"
                };
                return;
            }

            $uibModal.open({
                templateUrl: "changePasswordModal.html",
                controller: "ChangePasswordModalCtrl as vm",
                resolve: {
                    antiforgeryToken: function () {
                        return tokenInput.value;
                    }
                }
            });
        };

        vm.dismissMessage = function () {
            vm.message = null;
        };

        $rootScope.$on("dashboardMessage", function (event, message) {
            vm.message = message;
        });
    }

    angular.module("adminApp")
        .controller("ChangePasswordModalCtrl", ChangePasswordModalCtrl)
        .controller("AIWorkspaceCtrl", AIWorkspaceCtrl);

    // Presentation-only textarea sizing; no chat state or API behavior changes.
    angular.module("adminApp").directive("chatAutogrow", ["$window", "$timeout", function ($window, $timeout) {
        return {
            restrict: "A",
            link: function (scope, element, attrs) {
                var textarea = element[0];
                var timer;
                var lastWidth = 0;
                function resize() {
                    if (!textarea.clientWidth) { return; }
                    textarea.style.height = "auto";
                    var maximum = parseFloat($window.getComputedStyle(textarea).maxHeight) || 144;
                    var required = textarea.scrollHeight;
                    textarea.style.height = Math.min(required, maximum) + "px";
                    textarea.style.overflowY = required > maximum ? "auto" : "hidden";
                }
                var unwatch = scope.$watch(attrs.ngModel, function () {
                    $timeout.cancel(timer);
                    timer = $timeout(resize, 0, false);
                });
                element.on("input", resize);
                $window.addEventListener("resize", resize);
                var observer = $window.ResizeObserver ? new $window.ResizeObserver(function () {
                    if (textarea.clientWidth !== lastWidth) {
                        lastWidth = textarea.clientWidth;
                        resize();
                    }
                }) : null;
                if (observer) { observer.observe(textarea); }
                scope.$on("$destroy", function () {
                    unwatch();
                    $timeout.cancel(timer);
                    element.off("input", resize);
                    $window.removeEventListener("resize", resize);
                    if (observer) { observer.disconnect(); }
                });
            }
        };
    }]);

    ChangePasswordModalCtrl.$inject = ["$http", "$uibModalInstance", "antiforgeryToken"];
    function ChangePasswordModalCtrl($http, $uibModalInstance, antiforgeryToken) {
        var vm = this;
        vm.passwords = {
            current: "",
            new: "",
            confirmation: ""
        };
        vm.passwordVisibility = {
            current: false,
            new: false,
            confirmation: false
        };
        vm.errorMessage = "";
        vm.saving = false;

        vm.save = function () {
            if (vm.passwords.new !== vm.passwords.confirmation) {
                vm.errorMessage = "The new password and confirmation do not match.";
                return;
            }

            if (vm.passwords.new.length < 10 || vm.passwords.new.length > 256) {
                vm.errorMessage = "The new password must be between 10 and 256 characters.";
                return;
            }

            vm.saving = true;
            vm.errorMessage = "";

            $http.post("/Account/ChangePassword", {
                currentPassword: vm.passwords.current,
                newPassword: vm.passwords.new
            }, {
                headers: {
                    RequestVerificationToken: antiforgeryToken
                }
            })
                .then(function () {
                    $uibModalInstance.close();
                })
                .catch(function (error) {
                    vm.errorMessage = error.data && error.data.message
                        ? error.data.message
                        : "Unable to change the password. Please try again.";
                })
                .finally(function () {
                    vm.saving = false;
                });
        };

        vm.cancel = function () {
            $uibModalInstance.dismiss("cancel");
        };
    }

    AIWorkspaceCtrl.$inject = ["$http", "$q", "$rootScope", "$timeout", "$window"];
    function AIWorkspaceCtrl($http, $q, $rootScope, $timeout, $window) {
        var vm = this;
        vm.messages = [{
            role: "assistant",
            text: "Hello! I'm Reserva's AI assistant. How can I help you today?",
            createdAt: new Date(),
            isWelcome: true
        }];
        vm.suggestions = [
            {
                title: "Find Devices",
                description: "Search the inventory and check device details.",
                icon: "glyphicon-hdd",
                prompt: "Show me all devices and their availability."
            },
            {
                title: "Manage Clients",
                description: "Find client records and review their details.",
                icon: "glyphicon-user",
                prompt: "Show me the client list."
            },
            {
                title: "View Reservations",
                description: "Review current reservations and their status.",
                icon: "glyphicon-calendar",
                prompt: "Show me the active reservations."
            },
            {
                title: "Dashboard Summary",
                description: "Get a quick overview of system activity.",
                icon: "glyphicon-stats",
                prompt: "Give me a summary of the dashboard."
            }
        ];
        vm.message = "";
        vm.errorMessage = "";
        vm.failedMessage = "";
        vm.sending = false;
        vm.pendingAction = null;
        scrollToLatest();

        vm.send = function (suggestion, retry) {
            var message = suggestion ? suggestion.prompt : vm.message.trim();
            if (!message || vm.sending) {
                return;
            }

            var tokenInput = $window.document.querySelector(
                ".profile-logout-form input[name='__RequestVerificationToken']");
            if (!tokenInput || !tokenInput.value) {
                vm.errorMessage = "Unable to send a message. Refresh the page and try again.";
                return;
            }

            if (!retry) {
                vm.messages.push({ role: "user", text: message, createdAt: new Date() });
                vm.message = "";
            }
            vm.errorMessage = "";
            vm.sending = true;
            scrollToLatest();

            $http.post("/api/chatapi", {
                message: message,
                history: vm.messages.slice(0, -1).slice(-8).map(function (item) {
                    return { role: item.role, text: responseText(item).slice(0, 4000) };
                }),
                pendingAction: vm.pendingAction
            }, {
                headers: {
                    RequestVerificationToken: tokenInput.value
                }
            })
                .then(function (response) {
                    var item = {
                        role: "assistant",
                        text: response.data.response,
                        createdAt: new Date()
                    };
                    item.blocks = Array.isArray(response.data.blocks) ? response.data.blocks.filter(function (block) {
                        return block && (block.type === "text" ||
                            (block.type === "table" && Array.isArray(block.headings) && Array.isArray(block.rows)) ||
                            (block.type === "summary" && Array.isArray(block.items)));
                    }) : formatResponse(item.text);
                    if (!item.blocks.length) { item.blocks = formatResponse(item.text); }
                    item.loadedAt = response.data.loadedAt || null;
                    item.type = response.data.type || "text";
                    vm.failedMessage = "";
                    vm.pendingAction = response.data.pendingAction || null;
                    if (response.data.action) {
                        vm.pendingAction = null;
                        item.action = prepareAction(response.data.action);
                        item.type = "actionPreview";
                        if (!item.action) {
                            item.text += " I couldn't prepare that change safely. Please restate the request with the record name and required details.";
                            item.blocks = formatResponse(item.text);
                        }
                    }
                    vm.messages.push(item);
                    scrollToLatest();
                })
                .catch(function (error) {
                    vm.failedMessage = message;
                    vm.errorMessage = error.data && error.data.message
                        ? error.data.message
                        : "The AI assistant could not complete the request. Please try again.";
                })
                .finally(function () {
                    vm.sending = false;
                    scrollToLatest();
                });
        };

        function responseText(item) {
            var lines = [];
            (item.blocks || [{ type: "text", text: item.text }]).forEach(function (block) {
                if (block.title) { lines.push(block.title); }
                if (block.type === "text") { lines.push(block.text); }
                if (block.type === "summary") {
                    block.items.forEach(function (metric) { lines.push(metric.label + ": " + metric.value); });
                }
                if (block.type === "table") {
                    lines.push(block.headings.join("\t"));
                    block.rows.forEach(function (row) { lines.push(row.join("\t")); });
                    if (!block.rows.length && block.emptyMessage) { lines.push(block.emptyMessage); }
                }
            });
            if (item.action) {
                lines.push(item.action.title);
                item.action.details.forEach(function (detail) { lines.push(detail.label + ": " + detail.value); });
            }
            return lines.join("\n");
        }

        vm.copyResponse = function (item) {
            item.copyState = "";
            if (!$window.navigator || !$window.navigator.clipboard || !$window.navigator.clipboard.writeText) {
                item.copyState = "Copy unavailable. Select the response to copy it.";
                return;
            }
            $window.navigator.clipboard.writeText(responseText(item)).then(function () {
                $rootScope.$applyAsync(function () { item.copyState = "Copied"; });
            }, function () {
                $rootScope.$applyAsync(function () { item.copyState = "Copy failed. Select the response to copy it."; });
            });
        };

        vm.retryLast = function () {
            if (vm.failedMessage && !vm.sending) {
                vm.send({ prompt: vm.failedMessage }, true);
            }
        };

        vm.handleKeydown = function (event) {
            if (event.isComposing || event.keyCode === 229 || (event.originalEvent && event.originalEvent.isComposing)) {
                return;
            }
            if (event.which === 13 && !event.shiftKey) {
                event.preventDefault();
                vm.send();
            }
        };

        vm.confirmAction = function (item) {
            if (!item.action || item.action.status !== "pending") {
                return;
            }

            item.action.status = "saving";
            item.action.error = "";

            runAction(item.action.data)
                .then(function (response) {
                    item.action.status = "done";
                    refreshData(item.action.data.type);
                    var successMessage = response.data.message ||
                        (item.action.data.type === "createPhoneNumber"
                            ? "Phone number added successfully."
                            : "Done.");
                    vm.messages.push({
                        role: "assistant",
                        text: successMessage + " How else can I help you?",
                        createdAt: new Date()
                    });
                    scrollToLatest();
                })
                .catch(function (error) {
                    item.action.status = "pending";
                    item.action.error = error.data && error.data.message
                        ? error.data.message
                        : "The change could not be completed. Please try again.";
                });
        };

        vm.cancelAction = function (item) {
            if (item.action && item.action.status === "pending") {
                item.action.status = "cancelled";
            }
        };

        $rootScope.$on("tabChanged", function (event, tab) {
            if (tab === "aiworkspace") {
                scrollToLatest();
            }
        });

        function scrollToLatest() {
            $timeout(function () {
                var messagesElement = $window.document.querySelector(
                    ".ai-workspace .chat-messages");
                if (messagesElement) {
                    messagesElement.scrollTop = vm.messages.length === 1 && vm.messages[0].isWelcome
                        ? 0 : messagesElement.scrollHeight;
                }
            });
        }

        function formatResponse(text) {
            var lines = String(text || "").split(/\r?\n/);
            var blocks = [];
            var paragraph = [];
            function cells(line) {
                return line.trim().replace(/^\|/, "").replace(/\|$/, "").split("|").map(function (cell) { return cell.trim(); });
            }
            function flush() {
                if (paragraph.length) {
                    blocks.push({ type: "text", text: paragraph.join("\n") });
                    paragraph = [];
                }
            }
            for (var i = 0; i < lines.length; i++) {
                var headings = cells(lines[i]);
                var separator = i + 1 < lines.length ? cells(lines[i + 1]) : [];
                if (lines[i].indexOf("|") !== -1 && headings.length > 1 && separator.length === headings.length &&
                    separator.every(function (cell) { return /^:?-{3,}:?$/.test(cell); })) {
                    flush();
                    var rows = [];
                    i += 2;
                    while (i < lines.length && lines[i].indexOf("|") !== -1 && cells(lines[i]).length === headings.length) {
                        rows.push(cells(lines[i++]));
                    }
                    i--;
                    blocks.push({ type: "table", headings: headings, rows: rows });
                } else {
                    paragraph.push(lines[i]);
                }
            }
            flush();
            return blocks;
        }

        function prepareAction(action) {
            var labels = {
                createClient: "Add client",
                updateClient: "Update client",
                deleteClient: "Delete client",
                createDevice: "Add device",
                updateDevice: "Update device",
                deleteDevice: "Delete device",
                createPhoneNumber: "Add phone number",
                updatePhoneNumber: "Update phone number",
                deletePhoneNumber: "Delete phone number",
                createReservation: "Create reservation",
                endReservation: "End reservation"
            };
            if (!action || !labels[action.type]) {
                return null;
            }

            var details = [];
            if (action.id) {
                details.push({ label: "Record", value: "#" + action.id });
            }
            if (action.recordLabel) {
                details.push({ label: "Related record", value: action.recordLabel });
            }
            if (action.name) {
                details.push({ label: "Name", value: action.name });
            }
            if (action.clientType) {
                details.push({ label: "Type", value: action.clientType });
            }
            if (action.birthDate) {
                details.push({ label: "Birth date", value: action.birthDate });
            }
            if (action.number) {
                details.push({ label: "Number", value: action.number });
            }
            if (action.deviceName) {
                details.push({ label: "Device", value: action.deviceName });
            }
            if (action.deviceId) {
                details.push({ label: "Device ID", value: action.deviceId });
            }
            if (action.clientName) {
                details.push({ label: "Client", value: action.clientName });
            }
            if (action.clientId) {
                details.push({ label: "Client ID", value: action.clientId });
            }
            if (action.phoneNumber) {
                details.push({ label: "Phone", value: action.phoneNumber });
            }
            if (action.phoneNumberId) {
                details.push({ label: "Phone number ID", value: action.phoneNumberId });
            }
            if (action.beginDate) {
                details.push({ label: "Start", value: action.beginDate });
            }
            if (action.endDate) {
                details.push({ label: "End", value: action.endDate });
            }
            if (action.type === "deletePhoneNumber") {
                details.push({ label: "Also", value: "Its reservation history will be deleted." });
            } else if (action.type === "deleteClient") {
                details.push({ label: "Also", value: "Any active reservations for this client will be ended." });
            }

            if (["updateClient", "deleteClient", "updateDevice", "deleteDevice",
                "updatePhoneNumber", "deletePhoneNumber", "endReservation"].indexOf(action.type) !== -1 &&
                !action.id) {
                return null;
            }
            if (["createClient", "createDevice", "updateDevice"].indexOf(action.type) !== -1 &&
                !action.name) {
                return null;
            }
            if (action.type === "updateClient" &&
                !action.name && !action.clientType && !action.birthDate) {
                return null;
            }
            if (action.type === "createPhoneNumber" &&
                (!action.number || !action.deviceId)) {
                return null;
            }
            if (action.type === "updatePhoneNumber" &&
                (!action.id || (!action.number && !action.deviceId))) {
                return null;
            }
            if (action.type === "createClient" &&
                (!action.clientType || (action.clientType === "Individual" && !action.birthDate))) {
                return null;
            }
            if (action.type === "createReservation" && (!action.clientId || !action.phoneNumberId)) {
                return null;
            }

            return {
                data: action,
                title: labels[action.type],
                details: details,
                kind: action.type.indexOf("create") === 0 ? "create"
                    : action.type.indexOf("update") === 0 ? "update"
                        : action.type.indexOf("delete") === 0 ? "delete"
                            : action.type === "endReservation" ? "end" : "get",
                operation: action.type.indexOf("create") === 0 ? "Add"
                    : action.type.indexOf("update") === 0 ? "Update"
                        : action.type.indexOf("delete") === 0 ? "Delete"
                            : action.type === "endReservation" ? "End" : "Get",
                entity: action.type.indexOf("Client") !== -1 ? "Client"
                    : action.type.indexOf("Device") !== -1 ? "Device"
                        : action.type.indexOf("PhoneNumber") !== -1 ? "Phone number" : "Reservation",
                isDestructive: action.type.indexOf("delete") === 0 || action.type === "endReservation",
                status: "pending",
                error: ""
            };
        }

        function runAction(action) {
            var id = action.id;
            switch (action.type) {
                case "createClient":
                    return $http.post("/api/clientsapi/AddClient", {
                        name: action.name,
                        type: action.clientType === "Organization" ? 1 : 0,
                        birthDate: action.birthDate || null
                    });
                case "updateClient":
                    return updateClient(action);
                case "deleteClient":
                    return $http.delete("/api/clientsapi/DeleteClient/" + id);
                case "createDevice":
                    return $http.post("/api/devicesapi/AddDevice", { name: action.name });
                case "updateDevice":
                    return $http.put("/api/devicesapi/UpdateDevice/" + id, { name: action.name });
                case "deleteDevice":
                    return $http.delete("/api/devicesapi/DeleteDevice/" + id);
                case "createPhoneNumber":
                    return $http.post("/api/phonenumbersapi/AddPhoneNumber", {
                        number: action.number,
                        deviceId: action.deviceId
                    });
                case "updatePhoneNumber":
                    return updatePhoneNumber(action);
                case "deletePhoneNumber":
                    return $http.delete("/api/phonenumbersapi/DeletePhoneNumber/" + id);
                case "createReservation":
                    return $http.post("/api/reservationsapi/AddReservation", {
                        clientId: action.clientId,
                        phoneNumberId: action.phoneNumberId,
                        bed: action.beginDate || localDate()
                    });
                case "endReservation":
                    return $http.put("/api/reservationsapi/EndReservation/" + id, {
                        eed: action.endDate || localDate()
                    });
                default:
                    return $q.reject({ data: { message: "That action is not supported." } });
            }
        }

        function updateClient(action) {
            return $http.get("/api/clientsapi/GetAllClients").then(function (response) {
                var existing = null;
                for (var index = 0; index < response.data.length; index++) {
                    if (response.data[index].id === action.id) {
                        existing = response.data[index];
                        break;
                    }
                }
                if (!existing) {
                    return $q.reject({ data: { message: "Client not found." } });
                }

                return $http.put("/api/clientsapi/UpdateClient/" + action.id, {
                    name: action.name || existing.name,
                    type: action.clientType === "Organization" ? 1
                        : action.clientType === "Individual" ? 0
                            : existing.type,
                    birthDate: action.birthDate || existing.birthDate || null
                });
            });
        }

        function updatePhoneNumber(action) {
            return $http.get("/api/phonenumbersapi/GetAllPhoneNumbers").then(function (response) {
                var existing = null;
                for (var index = 0; index < response.data.length; index++) {
                    if (response.data[index].id === action.id) {
                        existing = response.data[index];
                        break;
                    }
                }
                if (!existing) {
                    return $q.reject({ data: { message: "Phone number not found." } });
                }

                return $http.put("/api/phonenumbersapi/UpdatePhoneNumber/" + action.id, {
                    number: action.number || existing.number,
                    deviceId: action.deviceId || existing.deviceId
                });
            });
        }

        function refreshData(actionType) {
            $rootScope.$broadcast("dashboardRefresh");
            $rootScope.$broadcast("reservationChanged");
            if (actionType.indexOf("Device") !== -1) {
                $rootScope.$broadcast("deviceChanged");
            }
        }

        function localDate() {
            var date = new Date();
            return date.getFullYear() + "-" +
                ("0" + (date.getMonth() + 1)).slice(-2) + "-" +
                ("0" + date.getDate()).slice(-2);
        }
    }
})();