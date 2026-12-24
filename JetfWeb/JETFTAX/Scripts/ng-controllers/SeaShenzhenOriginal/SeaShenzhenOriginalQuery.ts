interface SeaShenzhenOriginalQueryOption {
    Value: string;
    Text: string;
}

interface SeaShenzhenOriginalQuerySearchForm {
    dataDateStart: Date | null;
    dataDateEnd: Date | null;
    trackingNo: string;
    blNo: string;
    orderNo: string;
    jetfSerial: string;
    importer: string;
    importerPhone: string;
    taxPayment: string;
    dataType: string;
    hctSendStatus: string;
    isHctClosed: string;
    shipDateStart: Date | null;
    shipDateEnd: Date | null;
    noShipDate: boolean;
}

interface SeaShenzhenOriginalQueryRow {
    Id: number;
    DataDateText: string;
    DataTypeDisplay: string;
    MainNumber: string | null;
    ClearanceDateText: string | null;
    TrackingNo: string;
    BlNo: string;
    OrderNo: string;
    JetfSerial: string;
    HasJetfSerialSignReceipt: boolean;
    TransTimeText: string;
    TransName: string;
    Importer: string;
    ImporterAddress: string;
    ImporterPhone: string;
    ItemName: string;
    HctPalletFee: number | null;
    ShenzhenAgreedPalletFee: number | null;
    HctCod: number | null;
    CcText: string;
    Tax: number | null;
    Fee: number | null;
    QuantityText: string;
    Volume: number | null;
    GwText: string;
    DlvGwText: string;
    HctSendStatusText: string;
    ShipDateText: string;
    LatestHctStatus: string;
    LatestHctStatusTimeText: string;
    Memo: string;
    Claimant: string;
    TaxPayment: string;
}

interface SeaShenzhenOriginalQueryResponse {
    Data?: SeaShenzhenOriginalQueryRow[];
    TotalCount?: number;
    error?: string;
}

interface SeaShenzhenHctSendLogField {
    Name: string;
    Label: string;
    Value: string;
}

interface SeaShenzhenHctSendLogRow {
    Id: number;
    CreatedTimeText: string;
    Success: string;
    IsSuccess: boolean;
    ErrMsg: string;
    RequestFields: SeaShenzhenHctSendLogField[];
    RequestJson: string;
    ResponseJson: string;
}

interface SeaShenzhenHctSendLogResponse {
    Data?: SeaShenzhenHctSendLogRow[];
    error?: string;
}

interface SeaShenzhenHctSendLogState {
    jetfSerial: string;
    loading: boolean;
    logs: SeaShenzhenHctSendLogRow[];
}

interface SeaShenzhenOriginalQueryColumn {
    key: string;
    title: string;
}

interface SeaShenzhenOriginalQueryScope extends ng.IScope {
    data: SeaShenzhenOriginalQueryRow[];
    taxPaymentOptions: SeaShenzhenOriginalQueryOption[];
    dataTypeOptions: SeaShenzhenOriginalQueryOption[];
    hctSendStatusOptions: SeaShenzhenOriginalQueryOption[];
    isHctClosedOptions: SeaShenzhenOriginalQueryOption[];
    loading: boolean;
    isSearched: boolean;
    recordsInfo: string;
    currentPage: number;
    pageSize: string;
    totalCount: number;
    totalPages: number;
    startDatePopup: { opened: boolean };
    endDatePopup: { opened: boolean };
    shipStartDatePopup: { opened: boolean };
    shipEndDatePopup: { opened: boolean };
    dateOptions: any;
    searchForm: SeaShenzhenOriginalQuerySearchForm;
    openStartDatePopup: () => void;
    openEndDatePopup: () => void;
    changeNoShipDate: () => void;
    search: () => void;
    clearSearch: () => void;
    loadData: () => void;
    changePageSize: () => void;
    changePage: (page: number) => void;
    previousPage: () => void;
    nextPage: () => void;
    getPages: () => number[];
    parsePageSize: () => number;
    getCargoReceiptUrl: (cargoNumber: string) => string;
    canSearchHctTrackingNo: (trackingNo: string) => boolean;
    getHctTrackingUrl: (trackingNo: string) => string;
    hctSendLog: SeaShenzhenHctSendLogState;
    openHctSendLogModal: (item: SeaShenzhenOriginalQueryRow) => void;
    columnOptions: SeaShenzhenOriginalQueryColumn[];
    visibleColumns: { [key: string]: boolean };
    openColumnSetting: () => void;
    saveColumnSetting: () => void;
    setAllColumnsVisible: (visible: boolean) => void;
    getVisibleColumnCount: () => number;
}

mainApp.controller('SeaShenzhenOriginalQueryController', ['$scope', '$http', '$window', function (
    $scope: SeaShenzhenOriginalQueryScope,
    $http: ng.IHttpService,
    $window: ng.IWindowService
) {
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

    $scope.openColumnSetting = function (): void {
        $('#seaShenzhenColumnSettingModal').modal('show');
    };

    $scope.saveColumnSetting = function (): void {
        var hiddenKeys = $scope.columnOptions
            .filter(function (column) { return !$scope.visibleColumns[column.key]; })
            .map(function (column) { return column.key; });
        var expires = new Date();
        expires.setFullYear(expires.getFullYear() + 1);
        document.cookie = hiddenColumnsCookieName + '=' + encodeURIComponent(hiddenKeys.join(',')) +
            '; expires=' + expires.toUTCString() + '; path=/';
    };

    $scope.setAllColumnsVisible = function (visible: boolean): void {
        $scope.columnOptions.forEach(function (column) {
            $scope.visibleColumns[column.key] = visible;
        });
        $scope.saveColumnSetting();
    };

    $scope.getVisibleColumnCount = function (): number {
        return $scope.columnOptions.filter(function (column) {
            return $scope.visibleColumns[column.key];
        }).length;
    };

    $scope.openHctSendLogModal = function (item: SeaShenzhenOriginalQueryRow): void {
        // 每次開啟建立新的狀態物件，避免前一次較慢的回應覆蓋目前資料。
        var state: SeaShenzhenHctSendLogState = {
            jetfSerial: item.JetfSerial,
            loading: true,
            logs: []
        };
        $scope.hctSendLog = state;
        ($('#seaShenzhenHctSendLogModal') as any).modal('show');

        $http.get(Router.action('SeaShenzhenOriginalQuery', 'GetHctSendLogs'), { params: { id: item.Id } })
            .then(function (response: ng.IHttpResponse<SeaShenzhenHctSendLogResponse>): void {
                var result = response.data || {};
                if (result.error) {
                    alert('查詢傳送紀錄失敗: ' + result.error);
                    return;
                }

                state.logs = result.Data || [];
            })
            .catch(function (): void {
                alert('查詢傳送紀錄失敗，請稍後再試');
            })
            .finally(function (): void {
                state.loading = false;
            });
    };

    $scope.getCargoReceiptUrl = function (cargoNumber: string): string {
        return Router.action('Cargo', 'CargoSignReceipt') +
            '?cargoNumber=' + encodeURIComponent(normalizeText(cargoNumber));
    };

    $scope.canSearchHctTrackingNo = function (trackingNo: string): boolean {
        return normalizeText(trackingNo).length === 10;
    };

    $scope.getHctTrackingUrl = function (trackingNo: string): string {
        return Router.action('ShipmentInboundRecord', 'HctTracking') +
            '?trackingNo=' + encodeURIComponent(normalizeText(trackingNo));
    };

    $scope.openStartDatePopup = function (): void {
        $scope.startDatePopup.opened = true;
    };

    $scope.openEndDatePopup = function (): void {
        $scope.endDatePopup.opened = true;
    };

    $scope.changeNoShipDate = function (): void {
        // 沒有發送日期時，日期區間沒有作用，一併清除。
        if ($scope.searchForm.noShipDate) {
            $scope.searchForm.shipDateStart = null;
            $scope.searchForm.shipDateEnd = null;
        }
    };

    $scope.search = function (): void {
        $scope.currentPage = 1;
        $scope.loadData();
    };

    $scope.clearSearch = function (): void {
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

    $scope.loadData = function (): void {
        if (!isValidDateRange()) {
            return;
        }

        $scope.loading = true;

        $http.post(Router.action('SeaShenzhenOriginalQuery', 'SearchData'), buildRequest($scope.currentPage, $scope.parsePageSize()))
            .then(function (response: ng.IHttpResponse<SeaShenzhenOriginalQueryResponse>): void {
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
            .catch(function (): void {
                alert('查詢失敗，請稍後再試');
            })
            .finally(function (): void {
                $scope.loading = false;
            });
    };

    $scope.changePageSize = function (): void {
        $scope.currentPage = 1;
        $scope.loadData();
    };

    $scope.changePage = function (page: number): void {
        if (page < 1 || page > $scope.totalPages || page === $scope.currentPage) {
            return;
        }

        $scope.currentPage = page;
        $scope.loadData();
    };

    $scope.previousPage = function (): void {
        if ($scope.currentPage > 1) {
            $scope.currentPage--;
            $scope.loadData();
        }
    };

    $scope.nextPage = function (): void {
        if ($scope.currentPage < $scope.totalPages) {
            $scope.currentPage++;
            $scope.loadData();
        }
    };

    $scope.getPages = function (): number[] {
        var pages: number[] = [];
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

    $scope.parsePageSize = function (): number {
        return parseInt($scope.pageSize, 10);
    };

    // 從貨況查詢帶入託運單號時，直接執行查詢
    if ($scope.searchForm.jetfSerial) {
        $scope.search();
    }

    function normalizeText(value: string): string {
        return value ? value.toString().trim() : '';
    }

    function buildRequest(pageIndex: number, pageSize: number): any {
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

    function loadTaxPaymentOptions(): void {
        $http.get(Router.action('SeaShenzhenOriginalQuery', 'GetTaxPaymentOptions'))
            .then(function (response: ng.IHttpResponse<SeaShenzhenOriginalQueryOption[]>): void {
                $scope.taxPaymentOptions = response.data || [{ Value: '', Text: '全部' }];
            })
            .catch(function (): void {
                $scope.taxPaymentOptions = [{ Value: '', Text: '全部' }];
            });
    }

    function loadDataTypeOptions(): void {
        $http.get(Router.action('SeaShenzhenOriginalQuery', 'GetDataTypeOptions'))
            .then(function (response: ng.IHttpResponse<SeaShenzhenOriginalQueryOption[]>): void {
                $scope.dataTypeOptions = response.data || [{ Value: '', Text: '全部' }];
            })
            .catch(function (): void {
                $scope.dataTypeOptions = [{ Value: '', Text: '全部' }];
            });
    }

    function loadHctSendStatusOptions(): void {
        $http.get(Router.action('SeaShenzhenOriginalQuery', 'GetHctSendStatusOptions'))
            .then(function (response: ng.IHttpResponse<SeaShenzhenOriginalQueryOption[]>): void {
                $scope.hctSendStatusOptions = response.data || [{ Value: '', Text: '全部' }];
            })
            .catch(function (): void {
                $scope.hctSendStatusOptions = [{ Value: '', Text: '全部' }];
            });
    }

    function isValidDateRange(): boolean {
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

    function loadVisibleColumns(): { [key: string]: boolean } {
        var match = document.cookie.match(new RegExp('(?:^|; )' + hiddenColumnsCookieName + '=([^;]*)'));
        var hiddenKeys: string[] = [];
        var visibleColumns: { [key: string]: boolean } = {};

        try {
            hiddenKeys = match ? decodeURIComponent(match[1]).split(',') : [];
        } catch (e) {
            // Cookie 內容損壞時顯示全部欄位。
        }

        $scope.columnOptions.forEach(function (column) {
            visibleColumns[column.key] = hiddenKeys.indexOf(column.key) === -1;
        });

        return visibleColumns;
    }

    function updateRecordsInfo(): void {
        if ($scope.totalCount === 0) {
            $scope.recordsInfo = '共 0 筆';
            return;
        }

        var pageSize = $scope.parsePageSize();
        var start = ($scope.currentPage - 1) * pageSize + 1;
        var end = Math.min($scope.currentPage * pageSize, $scope.totalCount);
        $scope.recordsInfo = '顯示第 ' + start + ' 至 ' + end + ' 筆，共 ' + $scope.totalCount + ' 筆';
    }

    function formatDate(date: Date | null): string {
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
