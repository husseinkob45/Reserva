(function () {
    "use strict";

    angular.module("adminApp")
        .directive("clientTypeSelector", ClientTypeSelector);

    ClientTypeSelector.$inject = [];
    function ClientTypeSelector() {
        return {
            restrict: "E",
            scope: {
                selectedId: "=",
                onChange: "&",
                placeholder: "@"
            },
            templateUrl: "clientTypeSelectorTemplate.html",
            link: function (scope) {

                // The two client types — no API call needed
                scope.types = [
                    { value: 0, label: "Individual" },
                    { value: 1, label: "Organization" }
                ];

                scope.changed = function () {
                    if (scope.onChange) {
                        scope.onChange({ typeId: scope.selectedId });
                    }
                };

                scope.getData = function () {
                    return scope.selectedId;
                };
            }
        };
    }
})();
