mainApp.controller('SeaShenzhenOriginalQueryController', ['$scope', '$http', '$window', function ($scope, $http, $window) {
        // 只記錄隱藏的欄位，之後新增的欄位會預設顯示。
        var hiddenColumnsCookieName = 'SeaShenzhenOriginalQuery_HiddenColumns';
        $scope.columnOptions = [
            { key: 'seq', title: '序號' },
            { key: 'dataDate', title: '日期' },
            { key: 'dataType', title: '報關行' },
            { key: 'mainNumber', title: '主號' },
            { key: 'clearanceDate', title: '清關日期' },
            { key: 'trackingNo', title: '報關號碼' },
            { key: 'blNo', title: '提單號碼' },
            { key: 'orderNo', title: '訂單編號' },
            { key: 'jetfSerial', title: '託運單號' },
            { key: 'transTime', title: '廠商交易時間' },
            { key: 'transName', title: '寄件通路' },
            { key: 'importer', title: '收件人姓名' },
            { key: 'importerAddress', title: '收件門市地址' },
            { key: 'importerPhone', title: '收件人電話' },
            { key: 'itemName', title: '商品名稱' },
            { key: 'hctPalletFee', title: '新竹物流棧板費' },
            { key: 'shenzhenAgreedPalletFee', title: '新遞同意棧板費' },
            { key: 'hctCod', title: '新竹代收金額' },
            { key: 'cc', title: '代收金額' },
            { key: 'tax', title: '稅金' },
            { key: 'fee', title: '手續費' },
            { key: 'quantity', title: '數量' },
            { key: 'volume', title: '材積' },
            { key: 'gw', title: '重量' },
            { key: 'dlvGw', title: '新竹物流重量' },
            { key: 'hctSendStatus', title: '傳送新竹物流' },
            { key: 'shipDate', title: '發送日期' },
            { key: 'latestHctStatus', title: '最新貨況' },
            { key: 'latestHctStatusTime', title: '最新貨況時間' },
            { key: 'memo', title: '備註' },
            { key: 'claimant', title: '認領人' },
            { key: 'taxPayment', title: '稅金支付方式' }
        ];
        $scope.visibleColumns = loadVisibleColumns();
        $scope.data = [];
        $scope.taxPaymentOptions = [{ Value: '', Text: '全部' }];
        $scope.dataTypeOptions = [{ Value: '', Text: '全部' }];
        $scope.hctSendStatusOptions = [{ Value: '', Text: '全部' }];
        $scope.isHctClosedOptions = [
            { Value: '', Text: '全部' },
            { Value: 'true', Text: '已結案' },
            { Value: 'false', Text: '未結案' }
        ];
        $scope.loading = false;
        $scope.isSearched = false;
        $scope.recordsInfo = '';
        $scope.currentPage = 1;
        $scope.pageSize = '10';
        $scope.totalCount = 0;
        $scope.totalPages = 0;
        $scope.startDatePopup = { opened: false };
        $scope.endDatePopup = { opened: false };
        $scope.shipStartDatePopup = { opened: false };
        $scope.shipEndDatePopup = { opened: false };
        $scope.dateOptions = {
            formatYear: 'yyyy',
            maxDate: new Date(2099, 11, 31),
            minDate: new Date(2000, 0, 1),
            startingDay: 0,
            showWeeks: false
        };
        $scope.searchForm = {
            dataDateStart: null,
            dataDateEnd: null,
            trackingNo: '',
            blNo: '',
            orderNo: '',
            jetfSerial: normalizeText(new URLSearchParams($window.location.search).get('jetfSerial')),
            importer: '',
            importerPhone: '',
            taxPayment: '',
            dataType: '',
            hctSendStatus: '',
            isHctClosed: '',
            shipDateStart: null,
            shipDateEnd: null,
            noShipDate: false
        };
        $scope.hctSendLog = {
            jetfSerial: '',
            loading: false,
            logs: []
        };
        loadTaxPaymentOptions();
        loadDataTypeOptions();
        loadHctSendStatusOptions();
        $scope.openColumnSetting = function () {
            $('#seaShenzhenColumnSettingModal').modal('show');
        };
        $scope.saveColumnSetting = function () {
            var hiddenKeys = $scope.columnOptions
                .filter(function (column) { return !$scope.visibleColumns[column.key]; })
                .map(function (column) { return column.key; });
            var expires = new Date();
            expires.setFullYear(expires.getFullYear() + 1);
            document.cookie = hiddenColumnsCookieName + '=' + encodeURIComponent(hiddenKeys.join(',')) +
                '; expires=' + expires.toUTCString() + '; path=/';
        };
        $scope.setAllColumnsVisible = function (visible) {
            $scope.columnOptions.forEach(function (column) {
                $scope.visibleColumns[column.key] = visible;
            });
            $scope.saveColumnSetting();
        };
        $scope.getVisibleColumnCount = function () {
            return $scope.columnOptions.filter(function (column) {
                return $scope.visibleColumns[column.key];
            }).length;
        };
        $scope.openHctSendLogModal = function (item) {
            // 每次開啟建立新的狀態物件，避免前一次較慢的回應覆蓋目前資料。
            var state = {
                jetfSerial: item.JetfSerial,
                loading: true,
                logs: []
            };
            $scope.hctSendLog = state;
            $('#seaShenzhenHctSendLogModal').modal('show');
            $http.get(Router.action('SeaShenzhenOriginalQuery', 'GetHctSendLogs'), { params: { id: item.Id } })
                .then(function (response) {
                var result = response.data || {};
                if (result.error) {
                    alert('查詢傳送紀錄失敗: ' + result.error);
                    return;
                }
                state.logs = result.Data || [];
            })
                .catch(function () {
                alert('查詢傳送紀錄失敗，請稍後再試');
            })
                .finally(function () {
                state.loading = false;
            });
        };
        $scope.getCargoReceiptUrl = function (cargoNumber) {
            return Router.action('Cargo', 'CargoSignReceipt') +
                '?cargoNumber=' + encodeURIComponent(normalizeText(cargoNumber));
        };
        $scope.canSearchHctTrackingNo = function (trackingNo) {
            return normalizeText(trackingNo).length === 10;
        };
        $scope.getHctTrackingUrl = function (trackingNo) {
            return Router.action('ShipmentInboundRecord', 'HctTracking') +
                '?trackingNo=' + encodeURIComponent(normalizeText(trackingNo));
        };
        $scope.openStartDatePopup = function () {
            $scope.startDatePopup.opened = true;
        };
        $scope.openEndDatePopup = function () {
            $scope.endDatePopup.opened = true;
        };
        $scope.changeNoShipDate = function () {
            // 沒有發送日期時，日期區間沒有作用，一併清除。
            if ($scope.searchForm.noShipDate) {
                $scope.searchForm.shipDateStart = null;
                $scope.searchForm.shipDateEnd = null;
            }
        };
        $scope.search = function () {
            $scope.currentPage = 1;
            $scope.loadData();
        };
        $scope.clearSearch = function () {
            $scope.searchForm = {
                dataDateStart: null,
                dataDateEnd: null,
                trackingNo: '',
                blNo: '',
                orderNo: '',
                jetfSerial: '',
                importer: '',
                importerPhone: '',
                taxPayment: '',
                dataType: '',
                hctSendStatus: '',
                isHctClosed: '',
                shipDateStart: null,
                shipDateEnd: null,
                noShipDate: false
            };
            $scope.data = [];
            $scope.isSearched = false;
            $scope.recordsInfo = '';
            $scope.currentPage = 1;
            $scope.totalCount = 0;
            $scope.totalPages = 0;
        };
        $scope.loadData = function () {
            if (!isValidDateRange()) {
                return;
            }
            $scope.loading = true;
            $http.post(Router.action('SeaShenzhenOriginalQuery', 'SearchData'), buildRequest($scope.currentPage, $scope.parsePageSize()))
                .then(function (response) {
                var result = response.data || {};
                if (result.error) {
                    alert('查詢失敗: ' + result.error);
                    return;
                }
                $scope.data = result.Data || [];
                $scope.totalCount = result.TotalCount || 0;
                $scope.totalPages = Math.ceil($scope.totalCount / $scope.parsePageSize()) || 0;
                $scope.isSearched = true;
                updateRecordsInfo();
            })
                .catch(function () {
                alert('查詢失敗，請稍後再試');
            })
                .finally(function () {
                $scope.loading = false;
            });
        };
        $scope.changePageSize = function () {
            $scope.currentPage = 1;
            $scope.loadData();
        };
        $scope.changePage = function (page) {
            if (page < 1 || page > $scope.totalPages || page === $scope.currentPage) {
                return;
            }
            $scope.currentPage = page;
            $scope.loadData();
        };
        $scope.previousPage = function () {
            if ($scope.currentPage > 1) {
                $scope.currentPage--;
                $scope.loadData();
            }
        };
        $scope.nextPage = function () {
            if ($scope.currentPage < $scope.totalPages) {
                $scope.currentPage++;
                $scope.loadData();
            }
        };
        $scope.getPages = function () {
            var pages = [];
            var maxVisible = 10;
            var startPage = Math.max(1, $scope.currentPage - Math.floor(maxVisible / 2));
            var endPage = Math.min($scope.totalPages, startPage + maxVisible - 1);
            if (endPage - startPage < maxVisible - 1) {
                startPage = Math.max(1, endPage - maxVisible + 1);
            }
            for (var i = startPage; i <= endPage; i++) {
                pages.push(i);
            }
            return pages;
        };
        $scope.parsePageSize = function () {
            return parseInt($scope.pageSize, 10);
        };
        // 從貨況查詢帶入託運單號時，直接執行查詢
        if ($scope.searchForm.jetfSerial) {
            $scope.search();
        }
        function normalizeText(value) {
            return value ? value.toString().trim() : '';
        }
        function buildRequest(pageIndex, pageSize) {
            return {
                DataDateStart: formatDate($scope.searchForm.dataDateStart),
                DataDateEnd: formatDate($scope.searchForm.dataDateEnd),
                TrackingNo: $scope.searchForm.trackingNo,
                BlNo: $scope.searchForm.blNo,
                OrderNo: $scope.searchForm.orderNo,
                JetfSerial: $scope.searchForm.jetfSerial,
                Importer: $scope.searchForm.importer,
                ImporterPhone: $scope.searchForm.importerPhone,
                TaxPayment: $scope.searchForm.taxPayment,
                DataType: $scope.searchForm.dataType,
                HctSendStatus: $scope.searchForm.hctSendStatus,
                IsHctClosed: $scope.searchForm.isHctClosed,
                ShipDateStart: formatDate($scope.searchForm.shipDateStart),
                ShipDateEnd: formatDate($scope.searchForm.shipDateEnd),
                NoShipDate: $scope.searchForm.noShipDate,
                PageIndex: pageIndex,
                PageSize: pageSize
            };
        }
        function loadTaxPaymentOptions() {
            $http.get(Router.action('SeaShenzhenOriginalQuery', 'GetTaxPaymentOptions'))
                .then(function (response) {
                $scope.taxPaymentOptions = response.data || [{ Value: '', Text: '全部' }];
            })
                .catch(function () {
                $scope.taxPaymentOptions = [{ Value: '', Text: '全部' }];
            });
        }
        function loadDataTypeOptions() {
            $http.get(Router.action('SeaShenzhenOriginalQuery', 'GetDataTypeOptions'))
                .then(function (response) {
                $scope.dataTypeOptions = response.data || [{ Value: '', Text: '全部' }];
            })
                .catch(function () {
                $scope.dataTypeOptions = [{ Value: '', Text: '全部' }];
            });
        }
        function loadHctSendStatusOptions() {
            $http.get(Router.action('SeaShenzhenOriginalQuery', 'GetHctSendStatusOptions'))
                .then(function (response) {
                $scope.hctSendStatusOptions = response.data || [{ Value: '', Text: '全部' }];
            })
                .catch(function () {
                $scope.hctSendStatusOptions = [{ Value: '', Text: '全部' }];
            });
        }
        function isValidDateRange() {
            if ($scope.searchForm.dataDateStart && $scope.searchForm.dataDateEnd &&
                $scope.searchForm.dataDateStart > $scope.searchForm.dataDateEnd) {
                alert('開始日期不可大於結束日期');
                return false;
            }
            if ($scope.searchForm.shipDateStart && $scope.searchForm.shipDateEnd &&
                $scope.searchForm.shipDateStart > $scope.searchForm.shipDateEnd) {
                alert('發送日期起日不可晚於迄日');
                return false;
            }
            return true;
        }
        function loadVisibleColumns() {
            var match = document.cookie.match(new RegExp('(?:^|; )' + hiddenColumnsCookieName + '=([^;]*)'));
            var hiddenKeys = [];
            var visibleColumns = {};
            try {
                hiddenKeys = match ? decodeURIComponent(match[1]).split(',') : [];
            }
            catch (e) {
                // Cookie 內容損壞時顯示全部欄位。
            }
            $scope.columnOptions.forEach(function (column) {
                visibleColumns[column.key] = hiddenKeys.indexOf(column.key) === -1;
            });
            return visibleColumns;
        }
        function updateRecordsInfo() {
            if ($scope.totalCount === 0) {
                $scope.recordsInfo = '共 0 筆';
                return;
            }
            var pageSize = $scope.parsePageSize();
            var start = ($scope.currentPage - 1) * pageSize + 1;
            var end = Math.min($scope.currentPage * pageSize, $scope.totalCount);
            $scope.recordsInfo = '顯示第 ' + start + ' 至 ' + end + ' 筆，共 ' + $scope.totalCount + ' 筆';
        }
        function formatDate(date) {
            if (!date) {
                return '';
            }
            var currentDate = new Date(date);
            var month = '' + (currentDate.getMonth() + 1);
            var day = '' + currentDate.getDate();
            var year = currentDate.getFullYear();
            if (month.length < 2) {
                month = '0' + month;
            }
            if (day.length < 2) {
                day = '0' + day;
            }
            return [year, month, day].join('-');
        }
    }]);
