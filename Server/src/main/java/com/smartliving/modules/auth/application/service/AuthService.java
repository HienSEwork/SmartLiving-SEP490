package com.smartliving.modules.auth.application.service;

import com.smartliving.modules.auth.api.http.request.LoginRequest;
import com.smartliving.modules.auth.api.http.response.LoginResponse;
import org.springframework.stereotype.Service;

@Service
public class AuthService {
    public LoginResponse login(LoginRequest request) {
        if (!"demo@smartliving.local".equalsIgnoreCase(request.email())
                || !"demo123".equals(request.password())) {
            throw new IllegalArgumentException("Invalid email or password");
        }
        return new LoginResponse("demo-access-token", "usr_demo_001", "Demo Owner", "OWNER");
    }
}
