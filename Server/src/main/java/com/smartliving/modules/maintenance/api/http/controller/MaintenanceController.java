package com.smartliving.modules.maintenance.api.http.controller;

import com.smartliving.common.response.ApiResponse;
import org.springframework.web.bind.annotation.GetMapping;
import org.springframework.web.bind.annotation.RequestMapping;
import org.springframework.web.bind.annotation.RestController;

import java.util.List;
import java.util.Map;

@RestController
@RequestMapping("/api/v1/maintenance")
public class MaintenanceController {
    @GetMapping("/summary")
    public ApiResponse<List<Map<String, Object>>> summary() {
        return ApiResponse.ok(List.of(
                Map.of("id", "mnt_001", "room", "A-203", "title", "Air conditioner is not cooling", "status", "ASSIGNED", "priority", "HIGH"),
                Map.of("id", "mnt_002", "room", "B-101", "title", "Leaking faucet", "status", "IN_PROGRESS", "priority", "MEDIUM")
        ));
    }
}
